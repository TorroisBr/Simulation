param([switch]$OfflineAudit)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repoRoot
$dotnet = Join-Path $repoRoot '.tools\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet -PathType Leaf)) {
    throw "Pinned .NET SDK host is missing at $dotnet. Install SDK 10.0.404 into DungeonStudio\.tools\dotnet without changing global PATH."
}
$env:DOTNET_ROOT = Split-Path -Parent $dotnet
$env:DOTNET_CLI_HOME = Join-Path $repoRoot '.tools\dotnet-home'
$env:NUGET_PACKAGES = Join-Path $repoRoot '.tools\nuget-packages'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$sdkVersion = (& $dotnet --version).Trim()
if ($LASTEXITCODE -ne 0 -or $sdkVersion -ne '10.0.404') {
    throw "Expected pinned SDK 10.0.404, but the worktree-local host reports '$sdkVersion'."
}
$studioTestsLock = '.\tests\Dungeon.Studio.Tests\packages.lock.json'
$studioTestsLockExisted = Test-Path -LiteralPath $studioTestsLock -PathType Leaf
$restoreArgs = @(
    'restore', '.\DungeonStudio.sln',
    '--runtime', 'win-x64',
    '--configfile', '.\NuGet.Config',
    '--force-evaluate',
    '-p:RestorePackagesWithLockFile=true',
    '-p:RestoreUseStaticGraphEvaluation=true',
    '-m:1'
)
if ($OfflineAudit) {
    Write-Warning 'NuGet vulnerability auditing is disabled for this restore because the configured audit endpoint is unavailable.'
    $restoreArgs += '-p:NuGetAudit=false'
}
& $dotnet @restoreArgs
if ($LASTEXITCODE -ne 0) {
    if (-not $studioTestsLockExisted -and (Test-Path -LiteralPath $studioTestsLock -PathType Leaf)) {
        Remove-Item -LiteralPath $studioTestsLock
    }
    throw "Package resolution failed with exit code $LASTEXITCODE"
}
$lockFiles = @(
    '.\src\Dungeon.Core\packages.lock.json',
    '.\src\Dungeon.ProjectFiles\packages.lock.json',
    '.\src\Dungeon.Studio\packages.lock.json',
    '.\..\SharedDesktopUi\src\Simulation.Ui.Viewport\packages.lock.json',
    '.\tests\Dungeon.Tests\packages.lock.json',
    '.\tests\Dungeon.Studio.Tests\packages.lock.json'
)
foreach ($lockFile in $lockFiles) {
    if (-not (Test-Path -LiteralPath $lockFile -PathType Leaf)) {
        throw "Restore completed without producing the expected dependency lock: $lockFile"
    }
}
$studioLockData = Get-Content -LiteralPath $studioTestsLock -Raw | ConvertFrom-Json
$studioLockPackages = $studioLockData.dependencies.'net10.0'.PSObject.Properties.Name
foreach ($package in @('Avalonia.Headless.NUnit', 'Microsoft.NET.Test.Sdk', 'NUnit', 'NUnit3TestAdapter')) {
    if ($studioLockPackages -notcontains $package) {
        throw "Studio test lock is missing resolved package '$package'. Do not hand-edit the lock; restore packages successfully first."
    }
}
Write-Host 'Resolved package locks. Review and commit the six Dungeon Studio and shared viewport packages.lock.json files before building.'
