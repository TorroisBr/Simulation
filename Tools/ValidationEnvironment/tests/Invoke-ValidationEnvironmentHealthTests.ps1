$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$modulePath = Join-Path $PSScriptRoot '..\ValidationEnvironment.psm1'
Import-Module -Name $modulePath -Force
$assertCount = 0
function Assert-HealthTest {
    param([bool]$Condition,[string]$Message)
    if (-not $Condition) { throw $Message }
    $script:assertCount++
}

$originalTemp = [Environment]::GetEnvironmentVariable('TEMP','Process')
$originalTmp = [Environment]::GetEnvironmentVariable('TMP','Process')
$originalPath = [Environment]::GetEnvironmentVariable('PATH','Process')
$originalDotnetSetting = [Environment]::GetEnvironmentVariable('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH','Process')
$originalSentinel = [Environment]::GetEnvironmentVariable('SIMULATION_ENV_HEALTH_TEST_SECRET','Process')
try {
    [Environment]::SetEnvironmentVariable('TEMP',$PSScriptRoot,'Process')
    [Environment]::SetEnvironmentVariable('TMP',$PSScriptRoot,'Process')
    [Environment]::SetEnvironmentVariable('SIMULATION_ENV_HEALTH_TEST_SECRET','private-path-marker-E:\secret','Process')

    $prior = Set-SimulationDotNetValidationEnvironment
    Assert-HealthTest ([string]::Equals([Environment]::GetEnvironmentVariable('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH','Process'),'false',[StringComparison]::OrdinalIgnoreCase)) 'The .NET helper did not set the process-scoped false value.'
    Restore-SimulationDotNetValidationEnvironment -PreviousValue $prior
    Assert-HealthTest ([string]::Equals([Environment]::GetEnvironmentVariable('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH','Process'),$originalDotnetSetting,[StringComparison]::Ordinal)) 'The .NET helper did not restore the prior process value.'

    $snapshot = Get-SimulationValidationEnvironmentSnapshot -RunTempRoot $PSScriptRoot -ExpectedTempRoot $PSScriptRoot -MeasureRunTemp -WarnRunTempFiles 0 -WarnRunTempGiB 0 -MinimumFreeGiB 0 -WarnPathCharacters 0 -HighPathCharacters 0 -CriticalPathCharacters 0 -RequiredCommands @()
    Assert-HealthTest ($snapshot.runTempState -eq 'Complete') 'The run temp scan did not complete.'
    Assert-HealthTest ($snapshot.runTempFiles -ge 1 -and $snapshot.runTempBytes -gt 0) 'The run temp scan returned no files.'
    Assert-HealthTest ($snapshot.tempWarnState -eq 'WarningHeuristic') 'The configurable run temp threshold did not warn.'
    Assert-HealthTest ($snapshot.expectedTempRootMatched -eq $true) 'The process TEMP/TMP isolation check failed.'
    Assert-HealthTest ($snapshot.pathRisk -eq 'CriticalHeuristic') 'The configurable PATH warning bands were not applied.'
    $safeJson = ConvertTo-Json -InputObject $snapshot -Depth 8
    Assert-HealthTest (-not $safeJson.Contains('private-path-marker-E:\secret')) 'The public snapshot leaked a process environment value.'
    Assert-HealthTest (-not $safeJson.Contains($PSScriptRoot)) 'The public snapshot leaked the test path.'

    $pathLikeCommand = 'E:\private\dotnet.exe'
    $snapshotRejectedPath = $false
    $snapshotPathError = ''
    try { $null = Get-SimulationValidationEnvironmentSnapshot -MinimumFreeGiB 0 -RequiredCommands @($pathLikeCommand) } catch { $snapshotRejectedPath = $true; $snapshotPathError = $_.Exception.Message }
    Assert-HealthTest ($snapshotRejectedPath -and -not $snapshotPathError.Contains($pathLikeCommand)) 'Snapshot command validation did not reject a path without echoing it.'
    Assert-HealthTest ($snapshotPathError -eq 'Required command identifiers must be simple executable names, not paths.') 'Snapshot command validation returned a non-generic error.'

    $unchangedBefore = Get-SimulationValidationEnvironmentSnapshot -MinimumFreeGiB 0 -RequiredCommands @()
    $unchangedAfter = Get-SimulationValidationEnvironmentSnapshot -MinimumFreeGiB 0 -RequiredCommands @()
    $unchangedDelta = Compare-SimulationValidationEnvironmentSnapshots -BeforeSnapshot $unchangedBefore -AfterSnapshot $unchangedAfter
    Assert-HealthTest (-not $unchangedDelta.processPathChanged -and -not $unchangedDelta.userRegistryPathChanged -and -not $unchangedDelta.machineRegistryPathChanged) 'An unchanged real snapshot reported PATH drift.'

    $pathBefore = Get-SimulationValidationEnvironmentSnapshot -MinimumFreeGiB 0 -RequiredCommands @()
    [Environment]::SetEnvironmentVariable('PATH',($originalPath + ';E:\environment-health-private-test-token'),'Process')
    try {
        $pathAfter = Get-SimulationValidationEnvironmentSnapshot -MinimumFreeGiB 0 -RequiredCommands @()
        $pathDelta = Compare-SimulationValidationEnvironmentSnapshots -BeforeSnapshot $pathBefore -AfterSnapshot $pathAfter
    } finally {
        [Environment]::SetEnvironmentVariable('PATH',$originalPath,'Process')
    }
    Assert-HealthTest ($pathDelta.processPathChanged -and $pathDelta.processEnvironmentChanged) 'A process-scoped PATH mutation was not detected.'

    $beforeFacts = [pscustomobject]@{
        processPathFingerprint='before-path'; userPathFingerprint='user-before'; machinePathFingerprint='machine'
        processEnvironmentFingerprint='before-env'; missingUserPathEntries=0; runTempFiles=2; runTempBytes=7L
        availableDiskGiB=100.0; availableMemoryGiB=8.0; storageVolumes=@([pscustomobject]@{label='runTemp';availableGiB=100.0;state='AtOrAboveConfiguredFloor'}); processTreeState='Available'; processTreeDescendants=@('10|old')
    }
    $afterFacts = [pscustomobject]@{
        processPathFingerprint='after-path'; userPathFingerprint='user-after'; machinePathFingerprint='machine'
        processEnvironmentFingerprint='after-env'; missingUserPathEntries=2; runTempFiles=4; runTempBytes=19L
        availableDiskGiB=90.0; availableMemoryGiB=3.0; storageVolumes=@([pscustomobject]@{label='runTemp';availableGiB=90.0;state='AtOrAboveConfiguredFloor'}); processTreeState='Available'; processTreeDescendants=@('10|old','11|new')
    }
    $comparison = Compare-SimulationValidationEnvironmentFacts -Before $beforeFacts -After $afterFacts
    Assert-HealthTest ($comparison.processPathChanged -and $comparison.userRegistryPathChanged) 'The comparison missed process or persistent user PATH drift.'
    Assert-HealthTest ($comparison.inheritedUserPathEntriesLost -eq 2) 'The comparison missed inherited user PATH loss.'
    Assert-HealthTest ($comparison.runTempFileDelta -eq 2 -and $comparison.runTempByteDelta -eq 12) 'The comparison missed run temp growth.'
    Assert-HealthTest ($comparison.newVisibleOwnedDescendants -eq 1) 'The comparison missed a new visible owned descendant.'
    Assert-HealthTest ($comparison.storageVolumeDeltas.Count -eq 1 -and $comparison.storageVolumeDeltas[0].freeGiBDelta -eq -10) 'The comparison missed per-volume free-space change.'
    Assert-HealthTest ($comparison.pathAndOwnershipStatus -eq 'PathDriftObserved') 'The comparison returned the wrong path and ownership status.'

    $noPathDriftBefore = [pscustomobject]@{
        processPathFingerprint='same-path'; userPathFingerprint='same-user'; machinePathFingerprint='same-machine'
        processEnvironmentFingerprint='before-env'; missingUserPathEntries=0; runTempFiles=2; runTempBytes=7L
        availableDiskGiB=100.0; availableMemoryGiB=8.0; storageVolumes=@([pscustomobject]@{label='runTemp';availableGiB=100.0;state='AtOrAboveConfiguredFloor'}); processTreeState='Available'; processTreeDescendants=@()
    }
    $noPathDriftAfter = [pscustomobject]@{
        processPathFingerprint='same-path'; userPathFingerprint='same-user'; machinePathFingerprint='same-machine'
        processEnvironmentFingerprint='after-env'; missingUserPathEntries=0; runTempFiles=3; runTempBytes=11L
        availableDiskGiB=99.0; availableMemoryGiB=7.0; storageVolumes=@([pscustomobject]@{label='runTemp';availableGiB=99.0;state='AtOrAboveConfiguredFloor'}); processTreeState='Available'; processTreeDescendants=@()
    }
    $narrowStatus = Compare-SimulationValidationEnvironmentFacts -Before $noPathDriftBefore -After $noPathDriftAfter
    Assert-HealthTest ($narrowStatus.pathAndOwnershipStatus -eq 'NoPathOrOwnedChildDriftObservedByAvailableChecks') 'The narrow path and ownership status was incorrect.'
    Assert-HealthTest ($narrowStatus.processEnvironmentChanged -and $narrowStatus.runTempGrowthObserved -and $narrowStatus.storageResourceChangeObserved) 'Environment, temp, or resource changes were not reported independently from path and ownership status.'

    $readySnapshot = [pscustomobject]@{
        dotnetGlobalToolsPathDisabled=$true
        resolvedCommands=[ordered]@{ git=$true }
        diskFloorState='AtOrAboveConfiguredFloor'
        expectedTempRootMatched=$true
        runTempState='Complete'
    }
    Assert-HealthTest (Assert-SimulationValidationPreflight -Snapshot $readySnapshot -RequiredCommands @('git') -RequireDotNet) 'A valid preflight was rejected.'
    $blockedSnapshot = [pscustomobject]@{
        dotnetGlobalToolsPathDisabled=$false
        resolvedCommands=[ordered]@{}
        diskFloorState='AtOrAboveConfiguredFloor'
        expectedTempRootMatched=$true
        runTempState='Complete'
    }
    $preflightBlocked = $false
    try { $null = Assert-SimulationValidationPreflight -Snapshot $blockedSnapshot -RequireDotNet } catch { $preflightBlocked = $_.Exception.Message -like 'Preflight blocked:*' }
    Assert-HealthTest $preflightBlocked 'The preflight failed to enforce process-scoped .NET environment setup.'
    $diskBlocked = $false
    $blockedSnapshot.dotnetGlobalToolsPathDisabled = $true
    $blockedSnapshot.diskFloorState = 'BelowConfiguredFloor'
    try { $null = Assert-SimulationValidationPreflight -Snapshot $blockedSnapshot } catch { $diskBlocked = $_.Exception.Message -like 'Preflight blocked:*' }
    Assert-HealthTest $diskBlocked 'The preflight failed to enforce the configured disk floor.'
    $missingToolBlocked = $false
    $blockedSnapshot.diskFloorState = 'AtOrAboveConfiguredFloor'
    $blockedSnapshot.resolvedCommands = [ordered]@{ git=$false }
    try { $null = Assert-SimulationValidationPreflight -Snapshot $blockedSnapshot -RequiredCommands @('git') } catch { $missingToolBlocked = $_.Exception.Message -like 'Preflight blocked:*' }
    Assert-HealthTest $missingToolBlocked 'The preflight failed to detect a missing required tool.'
    $preflightRejectedPath = $false
    $preflightPathError = ''
    try { $null = Assert-SimulationValidationPreflight -Snapshot $blockedSnapshot -RequiredCommands @($pathLikeCommand) } catch { $preflightRejectedPath = $true; $preflightPathError = $_.Exception.Message }
    Assert-HealthTest ($preflightRejectedPath -and -not $preflightPathError.Contains($pathLikeCommand)) 'Preflight command validation did not reject a path without echoing it.'
    $tempBlocked = $false
    $blockedSnapshot.resolvedCommands = [ordered]@{}
    $blockedSnapshot.expectedTempRootMatched = $false
    try { $null = Assert-SimulationValidationPreflight -Snapshot $blockedSnapshot } catch { $tempBlocked = $_.Exception.Message -like 'Preflight blocked:*' }
    Assert-HealthTest $tempBlocked 'The preflight failed to detect a non-isolated TEMP/TMP.'
    $unmeasuredTempBlocked = $false
    $blockedSnapshot.expectedTempRootMatched = $null
    $blockedSnapshot.runTempState = 'NotRequested'
    try { $null = Assert-SimulationValidationPreflight -Snapshot $blockedSnapshot } catch { $unmeasuredTempBlocked = $_.Exception.Message -like 'Preflight blocked:*' }
    Assert-HealthTest $unmeasuredTempBlocked 'The preflight allowed an unverified or unmeasured temporary root.'
    $partialTempBlocked = $false
    $blockedSnapshot.expectedTempRootMatched = $true
    $blockedSnapshot.runTempState = 'Partial'
    try { $null = Assert-SimulationValidationPreflight -Snapshot $blockedSnapshot } catch { $partialTempBlocked = $_.Exception.Message -like 'Preflight blocked:*' }
    Assert-HealthTest $partialTempBlocked 'The preflight allowed a partial temporary-root inventory.'

    $moduleText = Get-Content -LiteralPath $modulePath -Raw
    Assert-HealthTest ($moduleText -notmatch '(?im)\bsetx\b|\breg\s+add\b|\bStop-Process\b|\bRemove-Item\b') 'The helper contains a persistent PATH writer, process killer, or cleanup command.'
    Assert-HealthTest ($moduleText -notmatch '(?i)SetEnvironmentVariable\([^\r\n]*EnvironmentVariableTarget\]::(User|Machine)') 'The helper contains a persistent environment writer.'
    Write-Output "Validation environment checks PASS: $assertCount assertions."
} finally {
    [Environment]::SetEnvironmentVariable('TEMP',$originalTemp,'Process')
    [Environment]::SetEnvironmentVariable('TMP',$originalTmp,'Process')
    [Environment]::SetEnvironmentVariable('PATH',$originalPath,'Process')
    [Environment]::SetEnvironmentVariable('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH',$originalDotnetSetting,'Process')
    [Environment]::SetEnvironmentVariable('SIMULATION_ENV_HEALTH_TEST_SECRET',$originalSentinel,'Process')
}
