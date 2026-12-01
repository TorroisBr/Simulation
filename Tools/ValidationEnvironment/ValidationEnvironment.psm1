Set-StrictMode -Version Latest

$script:EnvironmentSnapshotStates = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::OrdinalIgnoreCase)

function Get-SimulationEnvironmentFingerprint {
    param([AllowNull()][string]$Value)

    if ($null -eq $Value) { $Value = '<null>' }
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes($Value)
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $digest = $sha.ComputeHash($bytes)
        return [BitConverter]::ToString($digest).Replace('-', '').ToLowerInvariant()
    } finally {
        $sha.Dispose()
    }
}

function Get-SimulationRegistryPathFact {
    param([Parameter(Mandatory)][ValidateSet('User','Machine')][string]$Scope)

    $base = if ($Scope -ceq 'User') { [Microsoft.Win32.Registry]::CurrentUser } else { [Microsoft.Win32.Registry]::LocalMachine }
    $subKey = if ($Scope -ceq 'User') { 'Environment' } else { 'SYSTEM\CurrentControlSet\Control\Session Manager\Environment' }
    $key = $null
    try {
        $key = $base.OpenSubKey($subKey, $false)
        if ($null -eq $key) {
            return [pscustomobject]@{ state = 'Missing'; value = $null; kind = $null }
        }
        if ($key.GetValueNames() -notcontains 'Path') {
            return [pscustomobject]@{ state = 'Missing'; value = $null; kind = $null }
        }
        $value = $key.GetValue('Path', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
        return [pscustomobject]@{
            state = 'Read'
            value = if ($null -eq $value) { $null } else { [string]$value }
            kind = [string]$key.GetValueKind('Path')
        }
    } catch {
        return [pscustomobject]@{ state = 'Unavailable'; value = $null; kind = $null }
    } finally {
        if ($null -ne $key) { $key.Dispose() }
    }
}

function ConvertTo-SimulationPathEntrySet {
    param([AllowNull()][string]$PathValue, [switch]$ExpandVariables)

    $entries = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    if ([string]::IsNullOrEmpty($PathValue)) { return ,$entries }
    foreach ($entry in ($PathValue -split ';')) {
        $value = $entry.Trim()
        if ($value.Length -ge 2 -and $value.StartsWith('"') -and $value.EndsWith('"')) {
            $value = $value.Substring(1, $value.Length - 2)
        }
        if ($ExpandVariables) { $value = [Environment]::ExpandEnvironmentVariables($value) }
        $value = $value.Trim()
        if ($value.Length -gt 3) { $value = $value.TrimEnd('\','/') }
        if (-not [string]::IsNullOrWhiteSpace($value)) { [void]$entries.Add($value) }
    }
    return ,$entries
}

function Get-SimulationProcessEnvironmentFacts {
    $variables = [Environment]::GetEnvironmentVariables([EnvironmentVariableTarget]::Process)
    $names = [string[]]@($variables.Keys | ForEach-Object { [string]$_ })
    [Array]::Sort($names, [StringComparer]::OrdinalIgnoreCase)
    $parts = [Collections.Generic.List[string]]::new()
    $characterCount = 1
    foreach ($name in $names) {
        $value = [string]$variables[$name]
        $part = $name + '=' + $value
        $characterCount += $part.Length + 1
        $parts.Add($part)
    }
    $fingerprintInput = [string]::Join([char]0, $parts) + [char]0
    return [pscustomobject]@{
        count = $names.Count
        characters = $characterCount
        fingerprint = Get-SimulationEnvironmentFingerprint -Value $fingerprintInput
    }
}

function Get-SimulationRunTempFacts {
    param([AllowNull()][string]$Path)

    if ([string]::IsNullOrWhiteSpace($Path)) {
        return [pscustomobject]@{ state = 'NotRequested'; files = $null; bytes = $null; skippedReparsePoints = $null }
    }
    if (-not (Test-Path -LiteralPath $Path -PathType Container)) {
        return [pscustomobject]@{ state = 'Missing'; files = 0; bytes = 0L; skippedReparsePoints = 0 }
    }

    $scanRoot = [IO.Path]::GetFullPath($Path)
    $cursor = $scanRoot
    while (-not [string]::IsNullOrWhiteSpace($cursor)) {
        if (Test-Path -LiteralPath $cursor) {
            try {
                $ancestor = Get-Item -LiteralPath $cursor -Force -ErrorAction Stop
                if (($ancestor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                    return [pscustomobject]@{ state = 'ReparsePointPath'; files = $null; bytes = $null; skippedReparsePoints = 1 }
                }
            } catch {
                return [pscustomobject]@{ state = 'Partial'; files = $null; bytes = $null; skippedReparsePoints = 0 }
            }
        }
        $parent = [IO.Path]::GetDirectoryName($cursor.TrimEnd([IO.Path]::DirectorySeparatorChar,[IO.Path]::AltDirectorySeparatorChar))
        if ([string]::IsNullOrWhiteSpace($parent) -or $parent -ceq $cursor) { break }
        $cursor = $parent
    }

    $pending = [Collections.Generic.Stack[string]]::new()
    $pending.Push($scanRoot)
    [long]$fileCount = 0
    [long]$byteCount = 0
    [long]$skippedReparsePoints = 0
    $state = 'Complete'
    while ($pending.Count -gt 0) {
        $directory = $pending.Pop()
        try {
            foreach ($item in Get-ChildItem -LiteralPath $directory -Force -ErrorAction Stop) {
                if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                    $skippedReparsePoints++
                    continue
                }
                if ($item.PSIsContainer) {
                    $pending.Push($item.FullName)
                } else {
                    $fileCount++
                    $byteCount += [long]$item.Length
                }
            }
        } catch {
            $state = 'Partial'
        }
    }
    return [pscustomobject]@{ state = $state; files = $fileCount; bytes = $byteCount; skippedReparsePoints = $skippedReparsePoints }
}

function Get-SimulationProcessTreeFacts {
    param([Parameter(Mandatory)][int]$RootProcessId)

    try {
        $rows = @(Get-CimInstance -ClassName Win32_Process -Property ProcessId,ParentProcessId,CreationDate -ErrorAction Stop |
            ForEach-Object {
                [pscustomobject]@{
                    processId = [int]$_.ProcessId
                    parentProcessId = [int]$_.ParentProcessId
                    creation = [string]$_.CreationDate
                }
            })
    } catch {
        return [pscustomobject]@{ state = 'Unavailable'; descendants = @() }
    }

    $owned = [Collections.Generic.HashSet[int]]::new()
    $identities = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    [void]$owned.Add($RootProcessId)
    $changed = $true
    while ($changed) {
        $changed = $false
        foreach ($row in $rows) {
            if ($owned.Contains($row.parentProcessId) -and $owned.Add($row.processId)) {
                [void]$identities.Add(('{0}|{1}' -f $row.processId, $row.creation))
                $changed = $true
            }
        }
    }
    return [pscustomobject]@{ state = 'Available'; descendants = @($identities) }
}

function Assert-SimulationValidationCommandNames {
    param([AllowNull()][string[]]$Names)

    foreach ($name in $Names) {
        if ([string]::IsNullOrWhiteSpace($name) -or $name -notmatch '^[A-Za-z0-9][A-Za-z0-9_.-]{0,63}$') {
            throw 'Required command identifiers must be simple executable names, not paths.'
        }
    }
}

function Get-SimulationValidationEnvironmentSnapshot {
    [CmdletBinding()]
    param(
        [string]$RunTempRoot,
        [string]$ExpectedTempRoot,
        [hashtable]$StoragePaths = @{},
        [ValidateRange(0, 100000)][int]$WarnPathCharacters = 20000,
        [ValidateRange(0, 100000)][int]$HighPathCharacters = 25000,
        [ValidateRange(0, 100000)][int]$CriticalPathCharacters = 30000,
        [ValidateRange(0, 100000)][int]$WarnProcessEnvironmentCharacters = 32767,
        [ValidateRange(0, 1000000)][int]$WarnRunTempFiles = 25000,
        [ValidateRange(0, 1000000)][int]$WarnRunTempGiB = 10,
        [ValidateRange(0, 100000)][int]$MinimumFreeGiB = 8,
        [ValidateRange(0, 100000)][int]$WarnAvailableMemoryGiB = 2,
        [switch]$MeasureRunTemp,
        [switch]$IncludeProcessTree,
        [string[]]$RequiredCommands = @('git','pwsh')
    )

    Assert-SimulationValidationCommandNames -Names $RequiredCommands

    $processPath = [Environment]::GetEnvironmentVariable('PATH', [EnvironmentVariableTarget]::Process)
    $userPath = Get-SimulationRegistryPathFact -Scope User
    $machinePath = Get-SimulationRegistryPathFact -Scope Machine
    $environment = Get-SimulationProcessEnvironmentFacts
    $pathLength = if ($null -eq $processPath) { 0 } else { $processPath.Length }
    $processPathEntries = ConvertTo-SimulationPathEntrySet -PathValue $processPath
    $userPathEntries = if ($userPath.state -eq 'Read') {
        ConvertTo-SimulationPathEntrySet -PathValue $userPath.value -ExpandVariables:($userPath.kind -eq 'ExpandString')
    } else {
        [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    }
    $registryUserPathCharacters = if ($userPath.state -eq 'Read' -and $null -ne $userPath.value) { $userPath.value.Length } else { $null }
    $registryMachinePathCharacters = if ($machinePath.state -eq 'Read' -and $null -ne $machinePath.value) { $machinePath.value.Length } else { $null }
    $registryUserPathSegments = if ($userPath.state -eq 'Read' -and -not [string]::IsNullOrEmpty($userPath.value)) { @($userPath.value -split ';').Count } else { 0 }
    $registryMachinePathSegments = if ($machinePath.state -eq 'Read' -and -not [string]::IsNullOrEmpty($machinePath.value)) { @($machinePath.value -split ';').Count } else { 0 }
    $missingUserEntries = 0
    foreach ($entry in $userPathEntries) {
        if (-not $processPathEntries.Contains($entry)) { $missingUserEntries++ }
    }
    $inheritanceState = if ($userPath.state -eq 'Unavailable') {
        'Unknown'
    } elseif ($missingUserEntries -eq 0) {
        'Complete'
    } else {
        'MissingEntries'
    }

    $tools = [ordered]@{}
    foreach ($name in ($RequiredCommands | Sort-Object -CaseSensitive)) {
        $tools[$name] = $null -ne (Get-Command -Name $name -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1)
    }

    $tempEnvironment = [Environment]::GetEnvironmentVariable('TEMP', [EnvironmentVariableTarget]::Process)
    $tmpEnvironment = [Environment]::GetEnvironmentVariable('TMP', [EnvironmentVariableTarget]::Process)
    $tempMatchesExpected = $null
    if (-not [string]::IsNullOrWhiteSpace($ExpectedTempRoot)) {
        try {
            $expected = [IO.Path]::GetFullPath($ExpectedTempRoot).TrimEnd('\','/')
            $tempMatchesExpected = (
                (Test-Path -LiteralPath $expected -PathType Container -ErrorAction Stop) -and
                [string]::Equals([IO.Path]::GetFullPath($tempEnvironment).TrimEnd('\','/'), $expected, [StringComparison]::OrdinalIgnoreCase) -and
                [string]::Equals([IO.Path]::GetFullPath($tmpEnvironment).TrimEnd('\','/'), $expected, [StringComparison]::OrdinalIgnoreCase) -and
                [string]::Equals([IO.Path]::GetFullPath($RunTempRoot).TrimEnd('\','/'), $expected, [StringComparison]::OrdinalIgnoreCase)
            )
        } catch {
            $tempMatchesExpected = $false
        }
    }

    $runTemp = if ($MeasureRunTemp) { Get-SimulationRunTempFacts -Path $RunTempRoot } else {
        [pscustomobject]@{ state = 'NotRequested'; files = $null; bytes = $null; skippedReparsePoints = $null }
    }
    $storageInputs = @{}
    if ($StoragePaths.Count -gt 0) {
        foreach ($label in $StoragePaths.Keys) {
            if ([string]$label -notmatch '^[A-Za-z0-9_-]{1,32}$') { throw 'Storage labels must be short alphanumeric identifiers.' }
            $storageInputs[[string]$label] = [string]$StoragePaths[$label]
        }
    } else {
        $storageLabel = if ($RunTempRoot) { 'runTemp' } else { 'current' }
        $storageInputs[$storageLabel] = if ($RunTempRoot) { $RunTempRoot } else { (Get-Location).Path }
    }
    $storageVolumes = foreach ($label in ($storageInputs.Keys | Sort-Object -CaseSensitive)) {
        $available = $null
        try {
            $driveRoot = [IO.Path]::GetPathRoot($storageInputs[$label])
            $drive = [IO.DriveInfo]::new($driveRoot)
            if ($drive.IsReady) { $available = [math]::Round($drive.AvailableFreeSpace / 1GB, 3) }
        } catch { $available = $null }
        $state = if ($null -eq $available) { 'Unknown' } elseif ($available -lt $MinimumFreeGiB) { 'BelowConfiguredFloor' } else { 'AtOrAboveConfiguredFloor' }
        [pscustomobject]@{ label = [string]$label; availableGiB = $available; floorGiB = $MinimumFreeGiB; state = $state }
    }
    $knownStorage = @($storageVolumes | Where-Object { $null -ne $_.availableGiB })
    $freeDiskGiB = if ($knownStorage.Count -gt 0) { ($knownStorage | Measure-Object -Property availableGiB -Minimum).Minimum } else { $null }
    $diskFloorState = if (@($storageVolumes | Where-Object { $_.state -eq 'BelowConfiguredFloor' }).Count -gt 0) {
        'BelowConfiguredFloor'
    } elseif (@($storageVolumes | Where-Object { $_.state -eq 'Unknown' }).Count -gt 0) {
        'PartialOrUnknown'
    } else {
        'AtOrAboveConfiguredFloor'
    }

    $availableMemoryGiB = $null
    try {
        $os = Get-CimInstance -ClassName Win32_OperatingSystem -Property FreePhysicalMemory -ErrorAction Stop | Select-Object -First 1
        if ($null -ne $os -and $null -ne $os.FreePhysicalMemory) {
            $availableMemoryGiB = [math]::Round(([double]$os.FreePhysicalMemory / 1MB), 3)
        }
    } catch { $availableMemoryGiB = $null }

    $pathRisk = if ($pathLength -ge $CriticalPathCharacters) { 'CriticalHeuristic' } elseif ($pathLength -ge $HighPathCharacters) { 'HighHeuristic' } elseif ($pathLength -ge $WarnPathCharacters) { 'WarningHeuristic' } else { 'WithinConfiguredBand' }
    $processTree = if ($IncludeProcessTree) { Get-SimulationProcessTreeFacts -RootProcessId $PID } else {
        [pscustomobject]@{ state = 'NotRequested'; descendants = @() }
    }
    $snapshotId = [Guid]::NewGuid().ToString('N')
    $state = [pscustomobject]@{
        processPathFingerprint = Get-SimulationEnvironmentFingerprint -Value $processPath
        userPathFingerprint = Get-SimulationEnvironmentFingerprint -Value ($userPath.kind + '|' + $userPath.value + '|' + $userPath.state)
        machinePathFingerprint = Get-SimulationEnvironmentFingerprint -Value ($machinePath.kind + '|' + $machinePath.value + '|' + $machinePath.state)
        processEnvironmentFingerprint = $environment.fingerprint
        missingUserPathEntries = $missingUserEntries
        processEnvironmentCharacters = $environment.characters
        processEnvironmentBytesEstimate = [long]$environment.characters * 2
        registryUserPathCharacters = $registryUserPathCharacters
        registryUserPathSegments = $registryUserPathSegments
        registryMachinePathCharacters = $registryMachinePathCharacters
        registryMachinePathSegments = $registryMachinePathSegments
        runTempFiles = $runTemp.files
        runTempBytes = $runTemp.bytes
        availableDiskGiB = $freeDiskGiB
        storageVolumes = @($storageVolumes)
        availableMemoryGiB = $availableMemoryGiB
        processTreeState = $processTree.state
        processTreeDescendants = @($processTree.descendants)
    }
    $script:EnvironmentSnapshotStates[$snapshotId] = $state

    return [pscustomobject]@{
        schema = 'simulation-validation-environment/v1'
        snapshotId = $snapshotId
        capturedUtc = [DateTime]::UtcNow.ToString('o')
        processId = $PID
        pathCharacters = $pathLength
        pathEntries = $processPathEntries.Count
        pathRisk = $pathRisk
        processEnvironmentEntries = $environment.count
        processEnvironmentCharacters = $environment.characters
        processEnvironmentBytesEstimate = [long]$environment.characters * 2
        registryUserPathCharacters = $registryUserPathCharacters
        registryUserPathSegments = $registryUserPathSegments
        registryMachinePathCharacters = $registryMachinePathCharacters
        registryMachinePathSegments = $registryMachinePathSegments
        processEnvironmentRisk = if ($environment.characters -ge $WarnProcessEnvironmentCharacters) { 'WarningHeuristic' } else { 'WithinConfiguredBand' }
        registryUserPathState = $userPath.state
        registryMachinePathState = $machinePath.state
        inheritedUserPathState = $inheritanceState
        missingUserPathEntryCount = $missingUserEntries
        dotnetGlobalToolsPathDisabled = [string]::Equals([Environment]::GetEnvironmentVariable('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH', 'Process'), 'false', [StringComparison]::OrdinalIgnoreCase)
        resolvedCommands = $tools
        expectedTempRootMatched = $tempMatchesExpected
        runTempState = $runTemp.state
        runTempFiles = $runTemp.files
        runTempBytes = $runTemp.bytes
        skippedTempReparsePoints = $runTemp.skippedReparsePoints
        availableDiskGiB = $freeDiskGiB
        storageVolumes = @($storageVolumes)
        diskFloorGiB = $MinimumFreeGiB
        diskFloorState = $diskFloorState
        availableMemoryGiB = $availableMemoryGiB
        memoryWarningGiB = $WarnAvailableMemoryGiB
        memoryState = if ($null -eq $availableMemoryGiB) { 'Unknown' } elseif ($availableMemoryGiB -lt $WarnAvailableMemoryGiB) { 'WarningHeuristic' } else { 'WithinConfiguredBand' }
        processTreeState = $processTree.state
        visibleOwnedDescendantCount = @($processTree.descendants).Count
        tempWarnFileLimit = $WarnRunTempFiles
        tempWarnGiBLimit = $WarnRunTempGiB
        tempWarnState = if ($runTemp.state -ne 'Complete' -or $null -eq $runTemp.bytes) { 'UnknownOrPartial' } elseif (($runTemp.files -gt $WarnRunTempFiles) -or ($runTemp.bytes -gt ($WarnRunTempGiB * 1GB))) { 'WarningHeuristic' } else { 'WithinConfiguredBand' }
    }
}

function Compare-SimulationValidationEnvironmentFacts {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]$Before,
        [Parameter(Mandatory)]$After
    )

    $beforeChildren = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($identity in @($Before.processTreeDescendants)) { [void]$beforeChildren.Add([string]$identity) }
    $newChildren = @($After.processTreeDescendants | Where-Object { -not $beforeChildren.Contains([string]$_) })
    $pathChanged = $Before.processPathFingerprint -cne $After.processPathFingerprint
    $userRegistryChanged = $Before.userPathFingerprint -cne $After.userPathFingerprint
    $machineRegistryChanged = $Before.machinePathFingerprint -cne $After.machinePathFingerprint
    $lostUserPathEntries = [math]::Max(0, [int]$After.missingUserPathEntries - [int]$Before.missingUserPathEntries)
    $tempFileDelta = if ($null -ne $Before.runTempFiles -and $null -ne $After.runTempFiles) { [long]$After.runTempFiles - [long]$Before.runTempFiles } else { $null }
    $tempByteDelta = if ($null -ne $Before.runTempBytes -and $null -ne $After.runTempBytes) { [long]$After.runTempBytes - [long]$Before.runTempBytes } else { $null }
    $beforeVolumes = @{}
    foreach ($volume in @($Before.storageVolumes)) { $beforeVolumes[[string]$volume.label] = $volume }
    $storageVolumeDeltas = foreach ($volume in @($After.storageVolumes | Sort-Object -Property label)) {
        $label = [string]$volume.label
        $priorVolume = $beforeVolumes[$label]
        [pscustomobject]@{
            label = $label
            freeGiBDelta = if ($null -ne $priorVolume -and $null -ne $priorVolume.availableGiB -and $null -ne $volume.availableGiB) { [math]::Round([double]$volume.availableGiB - [double]$priorVolume.availableGiB, 3) } else { $null }
            beforeState = if ($null -ne $priorVolume) { [string]$priorVolume.state } else { 'NotCaptured' }
            afterState = [string]$volume.state
        }
    }
    $environmentChanged = $Before.processEnvironmentFingerprint -cne $After.processEnvironmentFingerprint
    $availableDiskGiBDelta = if ($null -ne $Before.availableDiskGiB -and $null -ne $After.availableDiskGiB) { [math]::Round([double]$After.availableDiskGiB - [double]$Before.availableDiskGiB, 3) } else { $null }
    $availableMemoryGiBDelta = if ($null -ne $Before.availableMemoryGiB -and $null -ne $After.availableMemoryGiB) { [math]::Round([double]$After.availableMemoryGiB - [double]$Before.availableMemoryGiB, 3) } else { $null }
    $knownTempDeltas = @()
    if ($null -ne $tempFileDelta) { $knownTempDeltas += $tempFileDelta }
    if ($null -ne $tempByteDelta) { $knownTempDeltas += $tempByteDelta }
    $runTempGrowthObserved = if ($knownTempDeltas.Count -eq 0) { $null } else { @($knownTempDeltas | Where-Object { $_ -gt 0 }).Count -gt 0 }
    $resourceDeltas = @($storageVolumeDeltas | ForEach-Object { $_.freeGiBDelta }) + @($availableDiskGiBDelta, $availableMemoryGiBDelta)
    $knownResourceDeltas = @($resourceDeltas | Where-Object { $null -ne $_ })
    $storageResourceChangeObserved = if ($knownResourceDeltas.Count -eq 0) { $null } else { @($knownResourceDeltas | Where-Object { $_ -ne 0 }).Count -gt 0 }
    return [pscustomobject]@{
        processPathChanged = $pathChanged
        processEnvironmentChanged = $environmentChanged
        userRegistryPathChanged = $userRegistryChanged
        machineRegistryPathChanged = $machineRegistryChanged
        inheritedUserPathEntriesLost = $lostUserPathEntries
        runTempFileDelta = $tempFileDelta
        runTempByteDelta = $tempByteDelta
        runTempGrowthObserved = $runTempGrowthObserved
        availableDiskGiBDelta = $availableDiskGiBDelta
        storageVolumeDeltas = @($storageVolumeDeltas)
        availableMemoryGiBDelta = $availableMemoryGiBDelta
        storageResourceChangeObserved = $storageResourceChangeObserved
        processTreeState = if ($Before.processTreeState -eq 'Available' -and $After.processTreeState -eq 'Available') { 'Available' } else { 'IncompleteOrUnavailable' }
        newVisibleOwnedDescendants = $newChildren.Count
        pathAndOwnershipStatus = if ($pathChanged -or $userRegistryChanged -or $machineRegistryChanged -or $lostUserPathEntries -gt 0) { 'PathDriftObserved' } elseif ($newChildren.Count -gt 0) { 'OwnedChildProcessesRemainVisible' } else { 'NoPathOrOwnedChildDriftObservedByAvailableChecks' }
    }
}

function Compare-SimulationValidationEnvironmentSnapshots {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]$BeforeSnapshot,
        [Parameter(Mandatory)]$AfterSnapshot
    )
    $beforeId = [string]$BeforeSnapshot.snapshotId
    $afterId = [string]$AfterSnapshot.snapshotId
    if (-not $script:EnvironmentSnapshotStates.ContainsKey($beforeId) -or -not $script:EnvironmentSnapshotStates.ContainsKey($afterId)) {
        throw 'Environment snapshots must be compared in the same PowerShell runspace where they were captured.'
    }
    $before = $script:EnvironmentSnapshotStates[$beforeId]
    $after = $script:EnvironmentSnapshotStates[$afterId]
    $result = Compare-SimulationValidationEnvironmentFacts -Before $before -After $after
    [void]$script:EnvironmentSnapshotStates.Remove($beforeId)
    [void]$script:EnvironmentSnapshotStates.Remove($afterId)
    return $result
}

function Set-SimulationDotNetValidationEnvironment {
    [CmdletBinding()]
    param()
    $previous = [Environment]::GetEnvironmentVariable('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH', [EnvironmentVariableTarget]::Process)
    [Environment]::SetEnvironmentVariable('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH', 'false', [EnvironmentVariableTarget]::Process)
    return $previous
}

function Restore-SimulationDotNetValidationEnvironment {
    [CmdletBinding()]
    param([AllowNull()][string]$PreviousValue)
    [Environment]::SetEnvironmentVariable('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH', $PreviousValue, [EnvironmentVariableTarget]::Process)
}

Export-ModuleMember -Function @(
    'Compare-SimulationValidationEnvironmentFacts',
    'Compare-SimulationValidationEnvironmentSnapshots',
    'Get-SimulationValidationEnvironmentSnapshot',
    'Restore-SimulationDotNetValidationEnvironment',
    'Set-SimulationDotNetValidationEnvironment'
)
function Assert-SimulationValidationPreflight {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]$Snapshot,
        [string[]]$RequiredCommands = @(),
        [switch]$RequireDotNet
    )

    Assert-SimulationValidationCommandNames -Names $RequiredCommands

    if ($RequireDotNet -and -not $Snapshot.dotnetGlobalToolsPathDisabled) {
        throw 'Preflight blocked: DOTNET_ADD_GLOBAL_TOOLS_TO_PATH must be false in the process before the first SDK command.'
    }
    foreach ($name in ($RequiredCommands | Sort-Object -CaseSensitive)) {
        if (-not $Snapshot.resolvedCommands.Contains($name) -or -not $Snapshot.resolvedCommands[$name]) {
            throw "Preflight blocked: required tool '$name' is not resolved as an application."
        }
    }
    if ($Snapshot.diskFloorState -eq 'BelowConfiguredFloor') {
        throw 'Preflight blocked: available disk space is below the configured operational floor.'
    }
    if ($Snapshot.expectedTempRootMatched -ne $true) {
        throw 'Preflight blocked: process TEMP/TMP and the measured run temp root were not verified against an existing isolated directory.'
    }
    if ($Snapshot.runTempState -ne 'Complete') {
        throw 'Preflight blocked: the run-scoped temp directory was not measured completely or contains an unsafe path.'
    }
    return $true
}

Export-ModuleMember -Function 'Assert-SimulationValidationPreflight'
