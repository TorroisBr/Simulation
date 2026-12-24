param(
    [Parameter(Mandatory)][ValidateSet('City','Dungeon','Atlas')][string]$Product,
    [Parameter(Mandatory)][string]$SourceRoot,
    [Parameter(Mandatory)][string]$PackageRoot,
    [Parameter(Mandatory)][string]$SourceSha,
    [string]$HostRoot,
    [string]$HostManifestSha256,
    [string]$HostExeSha256,
    [string]$HostSourceSha
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
function Get-FileDigest([string]$Path) {
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}
function Invoke-CheckedDotnet([string[]]$Arguments) {
    & $script:Dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed with exit $LASTEXITCODE" }
}
function Get-SafeFile([string]$Root, [string]$Relative) {
    if ([IO.Path]::IsPathRooted($Relative) -or $Relative -match '(^|[/\\])\.\.?([/\\]|$)' -or $Relative.Contains(':')) {
        throw 'Unsafe relative path'
    }
    $full = [IO.Path]::GetFullPath((Join-Path $Root $Relative))
    $prefix = [IO.Path]::GetFullPath($Root).TrimEnd([char]92,[char]47) + [IO.Path]::DirectorySeparatorChar
    if (!$full.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase)) { throw 'Path outside root' }
    $item = Get-Item -LiteralPath $full
    if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Invalid file' }
    $parent = $item.Directory
    while ($null -ne $parent -and $parent.FullName.Length -ge $prefix.Length - 1) {
        if ($parent.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Reparse directory' }
        if ($parent.FullName.TrimEnd([char]92,[char]47) -eq $prefix.TrimEnd([char]92,[char]47)) { break }
        $parent = $parent.Parent
    }
    $full
}
function Assert-X64Exe([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    $reader = [IO.BinaryReader]::new($stream)
    try {
        if ($reader.ReadUInt16() -ne 0x5a4d) { throw 'Missing MZ header' }
        $stream.Position = 0x3c
        $offset = $reader.ReadInt32()
        if ($offset -lt 0x40 -or $offset -gt ($stream.Length - 6)) { throw 'Invalid PE offset' }
        $stream.Position = $offset
        if ($reader.ReadUInt32() -ne 0x4550 -or $reader.ReadUInt16() -ne 0x8664) { throw 'Expected x64 PE' }
    } finally { $reader.Dispose(); $stream.Dispose() }
}
if ($SourceSha -notmatch '^[0-9a-f]{40}$') { throw 'Invalid source SHA' }
$SourceRoot = [IO.Path]::GetFullPath($SourceRoot)
$PackageRoot = [IO.Path]::GetFullPath($PackageRoot)
if (Test-Path -LiteralPath $PackageRoot) { throw 'Package directory must be fresh' }
$head = (& git -C $SourceRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $head -ne $SourceSha) { throw 'Source HEAD mismatch' }
$tree = (& git -C $SourceRoot rev-parse 'HEAD^{tree}').Trim()
if ($LASTEXITCODE -ne 0) { throw 'Source tree unavailable' }
$dirty = @(& git -C $SourceRoot status --porcelain --untracked-files=no)
if ($LASTEXITCODE -ne 0 -or $dirty.Count) { throw 'Tracked source is modified' }
if ($Product -eq 'Atlas' -and
    ($HostManifestSha256 -notmatch '^[0-9a-fA-F]{64}$' -or $HostExeSha256 -notmatch '^[0-9a-fA-F]{64}$' -or
     $HostSourceSha -notmatch '^[0-9a-f]{40}$' -or !$HostRoot -or !(Test-Path -LiteralPath $HostRoot -PathType Container))) {
    throw 'Missing reviewed Host payload or pins'
}
$atlasPinBlob = $null
if ($Product -eq 'Atlas') {
    $pinPath = 'WorldAtlas/src/WorldAtlas.Desktop/Live/LiveHostProcessSession.cs'
    $pinFile = Get-SafeFile $SourceRoot $pinPath
    $atlasPinBlob = (& git -C $SourceRoot rev-parse "HEAD:$pinPath").Trim()
    if ($LASTEXITCODE -ne 0) { throw 'Atlas pin source is not tracked' }
    $pinActual = (& git -C $SourceRoot hash-object --no-filters $pinFile).Trim()
    if ($LASTEXITCODE -ne 0 -or $pinActual -ne $atlasPinBlob) { throw 'Atlas pin source bytes differ from Git' }
    $pinText = [IO.File]::ReadAllText($pinFile)
    $pinMatches = [regex]::Matches($pinText, '(?m)^\s*internal const string ExpectedExecutableSha256 = "([0-9a-f]{64})";\s*$')
    if ($pinText -notmatch 'internal sealed class PinnedLiveHostSessionFactory\s*:' -or $pinMatches.Count -ne 1) {
        throw 'Atlas fixed Host pin could not be identified'
    }
    if ($pinMatches[0].Groups[1].Value -ne $HostExeSha256.ToLowerInvariant()) {
        throw 'Reviewed Host executable does not match the exact Atlas candidate pin'
    }
}
switch ($Product) {
    City {
        $directory = 'CityStudio'
        $project = 'src/City.Studio/City.Studio.csproj'
        $exe = 'City.Studio.exe'
        $fixtures = @(@{ source='CityStudio/tests/City.Tests/Golden/seed-0.city.json'; target='city/seed-0.city.json' })
        $content = @()
        $instructions = 'Abra o documento city/seed-0.city.json em fixtures. Confira a seleção de camadas e exporte um PNG novo. Verifique o arquivo exportado sem alterar o original.'
    }
    Dungeon {
        $directory = 'DungeonStudio'
        $project = 'src/Dungeon.Studio/Dungeon.Studio.csproj'
        $exe = 'DungeonStudio.exe'
        $fixtures = @(
            @{ source='DungeonStudio/tests/Dungeon.Tests/Golden/0.dungeon.json'; target='compact/seed-0.dungeon.json' }
            @{ source='DungeonStudio/tests/fixtures/atlas-c/orthogonal-parallel-wide.dungeon.json'; target='parallel/orthogonal-parallel-wide.dungeon.json' }
        )
        $content = @('DungeonStudio/content/core/core.json','DungeonStudio/content/core/manifest.json')
        $instructions = 'Abra os documentos em fixtures com --open e o caminho entre aspas. Selecione uma sala, ajuste o enquadramento e exporte um PNG novo. Confira a legenda e as passagens. Preserve os originais.'
    }
    Atlas {
        $directory = 'WorldAtlas'
        $project = 'src/WorldAtlas.Desktop/WorldAtlas.Desktop.csproj'
        $exe = 'WorldAtlas.Desktop.exe'
        $fixtures = @(
            @{ source='WorldAtlas/fixtures/city/seed-0.city.json'; target='city/seed-0.city.json' }
            @{ source='WorldAtlas/fixtures/demo/observation-day-1.json'; target='demo/observation-day-1.json' }
            @{ source='WorldAtlas/fixtures/demo/observation-day-2.json'; target='demo/observation-day-2.json' }
        )
        $content = @()
        $instructions = 'No painel Live Lab, inicie o perfil de população, selecione uma City e confira a revisão. Vincule uma cópia do documento em fixtures. Verifique Step e Stop. Teste o perfil legado em uma sessão separada.'
    }
}
if (!$env:NATIVE_DOTNET -or !(Test-Path -LiteralPath $env:NATIVE_DOTNET -PathType Leaf)) { throw 'Missing isolated SDK host' }
$script:Dotnet = $env:NATIVE_DOTNET
Push-Location (Join-Path $SourceRoot $directory)
try {
    $version = (& $script:Dotnet --version).Trim()
    if ($LASTEXITCODE -ne 0 -or $version -ne '10.0.404') { throw 'SDK version mismatch' }
    New-Item -ItemType Directory -Path $PackageRoot | Out-Null
    $publish = Join-Path $PackageRoot 'win-x64'
    if ($Product -in @('City','Atlas')) {
        # A global RID changes the referenced City lock graphs.
        $solution = if ($Product -eq 'City') { 'CityStudio.sln' } else { 'WorldAtlas.sln' }
        Invoke-CheckedDotnet @('restore',$solution,'--locked-mode','-p:NuGetAudit=true','-p:BuildInParallel=false','-m:1')
        Invoke-CheckedDotnet @('publish',$project,'--configuration','Release','--runtime','win-x64','--self-contained','true','--no-restore','--output',$publish,'-p:BuildInParallel=false','-p:UseSharedCompilation=false','-m:1')
    } else {
        Invoke-CheckedDotnet @('restore',$project,'--locked-mode','--runtime','win-x64','-p:Configuration=Release','-p:SelfContained=true','-p:RuntimeFrameworkVersion=10.0.15','-p:NuGetAudit=true','-m:1')
        Invoke-CheckedDotnet @('publish',$project,'--configuration','Release','--runtime','win-x64','--self-contained','true','--no-restore','--output',$publish,'-p:RuntimeFrameworkVersion=10.0.15','-p:BuildInParallel=false','-p:UseSharedCompilation=false','-m:1','-nr:false')
    }
} finally { Pop-Location }
$exePath = Get-SafeFile $publish $exe
Assert-X64Exe $exePath
foreach ($name in @('coreclr.dll','hostfxr.dll','hostpolicy.dll')) { $null = Get-SafeFile $publish $name }
$runtimeConfig = Get-SafeFile $publish ([IO.Path]::ChangeExtension($exe,'runtimeconfig.json'))
$runtimeData = Get-Content -LiteralPath $runtimeConfig -Raw | ConvertFrom-Json
if ('10.0.15' -notin @($runtimeData.runtimeOptions.includedFrameworks | ForEach-Object { $_.version })) { throw 'Unexpected bundled runtime version' }
foreach ($source in $content) {
    $original = Get-SafeFile $SourceRoot $source
    $name = [IO.Path]::GetFileName($source)
    $copy = Get-SafeFile $publish "content/core/$name"
    if ((Get-FileDigest $original) -ne (Get-FileDigest $copy)) { throw 'Published content mismatch' }
}
foreach ($entry in $fixtures) {
    $original = Get-SafeFile $SourceRoot $entry.source
    $blob = (& git -C $SourceRoot rev-parse "HEAD:$($entry.source)").Trim()
    $actual = (& git -C $SourceRoot hash-object --no-filters $original).Trim()
    if ($LASTEXITCODE -ne 0 -or $blob -ne $actual) { throw 'Fixture checkout differs from Git blob' }
    $target = Join-Path (Join-Path $PackageRoot 'fixtures') $entry.target
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
    [IO.File]::Copy($original,$target,$false)
    if ((Get-FileDigest $original) -ne (Get-FileDigest $target)) { throw 'Fixture copy mismatch' }
}
if ($Product -eq 'Atlas') {
    if ($HostManifestSha256 -notmatch '^[0-9a-fA-F]{64}$' -or $HostExeSha256 -notmatch '^[0-9a-fA-F]{64}$' -or $HostSourceSha -notmatch '^[0-9a-f]{40}$') { throw 'Missing reviewed Host pins' }
    $hostManifest = Get-SafeFile $HostRoot 'native-manifest.json'
    if ((Get-FileDigest $hostManifest) -ne $HostManifestSha256) { throw 'Host manifest pin mismatch' }
    $hostData = Get-Content -LiteralPath $hostManifest -Raw | ConvertFrom-Json
    if ($hostData.schema -ne 'simulation-host-native/v1' -or $hostData.sourceCommit -ne $HostSourceSha -or $hostData.runtimeMode -notin @('self-contained-win-x64','portable-win-x64')) { throw 'Host provenance or runtime mismatch' }
    $hostTarget = Join-Path $publish 'LabHost'
    if (Test-Path -LiteralPath $hostTarget) { throw 'Unexpected preexisting Host payload' }
    $seenHost = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($file in $hostData.files) {
        if (!$seenHost.Add($file.path.Replace([char]92,[char]47))) { throw 'Duplicate Host path' }
        $original = Get-SafeFile $HostRoot $file.path
        if ((Get-Item -LiteralPath $original).Length -ne $file.length -or (Get-FileDigest $original) -ne $file.sha256) { throw 'Host inventory mismatch' }
        $target = Join-Path $hostTarget $file.path
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
        [IO.File]::Copy($original,$target,$false)
    }
    $hostFiles = @(Get-ChildItem -LiteralPath $HostRoot -Recurse -Force)
    if (@($hostFiles | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count -or @($hostFiles | Where-Object { !$_.PSIsContainer }).Count -ne ($seenHost.Count + 1)) { throw 'Unexpected Host artifact contents' }
    $hostExe = Get-SafeFile $hostTarget 'Simulation.Lab.GenesisNet10.exe'
    Assert-X64Exe $hostExe
    if ((Get-FileDigest $hostExe) -ne $HostExeSha256) { throw 'Host apphost pin mismatch' }
    foreach ($name in @('Simulation.Lab.GenesisNet10.dll','Simulation.Lab.GenesisNet10.deps.json','Simulation.Lab.GenesisNet10.runtimeconfig.json')) { $null = Get-SafeFile $hostTarget $name }
    if ($hostData.runtimeMode -eq 'self-contained-win-x64') {
        foreach ($name in @('coreclr.dll','hostfxr.dll','hostpolicy.dll')) { $null = Get-SafeFile $hostTarget $name }
    } else {
        foreach ($name in @('runtime/dotnet.exe','runtime/host/fxr/10.0.15/hostfxr.dll','runtime/shared/Microsoft.NETCore.App/10.0.15/coreclr.dll')) { $null = Get-SafeFile $hostTarget $name }
        $launcher = @'
$ErrorActionPreference = 'Stop'
$env:DOTNET_ROOT = Join-Path $PSScriptRoot 'win-x64/LabHost/runtime'
$env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
$env:DOTNET_MULTILEVEL_LOOKUP = '0'
& (Join-Path $PSScriptRoot 'win-x64/WorldAtlas.Desktop.exe')
exit $LASTEXITCODE
'@
        [IO.File]::WriteAllText((Join-Path $PackageRoot 'Abrir.ps1'),$launcher,[Text.UTF8Encoding]::new($false))
    }
}
$guide = @"
$Product — pacote de aceitação Windows x64

Preparação
Extraia todo o pacote. Preserve a pasta win-x64 e seus arquivos de runtime.
A interação manual exige autorização explícita do proprietário para a sessão.

Abrir
Execute win-x64\$exe. Os documentos editáveis estão em fixtures.

Verificação
$instructions

Registre PASS/FAIL e o primeiro passo com falha. Não altere os arquivos originais.
Para repetir, copie os documentos para uma pasta de trabalho nova.
"@
[IO.File]::WriteAllText((Join-Path $PackageRoot 'LEIA-ME.txt'),$guide,[Text.UTF8Encoding]::new($false))
if (Test-Path -LiteralPath (Join-Path $PackageRoot 'Abrir.ps1')) {
    [IO.File]::AppendAllText((Join-Path $PackageRoot 'LEIA-ME.txt'),"`r`nPara usar o runtime portátil do Host, execute: pwsh -NoProfile -File .\\Abrir.ps1`r`nNão execute diretamente o Atlas neste modo.`r`n",[Text.UTF8Encoding]::new($false))
}
$all = @(Get-ChildItem -LiteralPath $PackageRoot -Force -Recurse)
if (@($all | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count) { throw 'Package contains reparse points' }
$files = @($all | Where-Object { !$_.PSIsContainer } | Sort-Object FullName | ForEach-Object {
    @{ path=[IO.Path]::GetRelativePath($PackageRoot,$_.FullName).Replace([char]92,[char]47); length=$_.Length; sha256=(Get-FileDigest $_.FullName) }
})
$manifest = @{
    schema='simulation-native-package/v1'; product=$Product; sourceCommit=$SourceSha; sourceTree=$tree
    sdk='10.0.404'; runtime='10.0.15'; rid='win-x64'; selfContained=$true
    executable="win-x64/$exe"; executableSha256=(Get-FileDigest $exePath)
    hostManifestSha256=$HostManifestSha256; hostExeSha256=$HostExeSha256; hostSourceSha=$HostSourceSha
    atlasPinSourceBlob=$atlasPinBlob
    runId=$env:GITHUB_RUN_ID; files=$files
}
$manifestPath = Join-Path $PackageRoot 'native-manifest.json'
[IO.File]::WriteAllText($manifestPath,($manifest | ConvertTo-Json -Depth 8),[Text.UTF8Encoding]::new($false))
$verify = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
foreach ($file in $verify.files) {
    $path = Get-SafeFile $PackageRoot $file.path
    if ((Get-Item -LiteralPath $path).Length -ne $file.length -or (Get-FileDigest $path) -ne $file.sha256) { throw 'Final package mismatch' }
}
if (@(Get-ChildItem -LiteralPath $PackageRoot -Recurse -File -Force).Count -ne (@($verify.files).Count + 1)) { throw 'Final inventory count mismatch' }
Write-Host "Verified $($verify.files.Count) files; manifest SHA256 $(Get-FileDigest $manifestPath)"
