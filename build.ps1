param(
    [ValidateSet('build','rebuild','all','clean','restore','deploy','help')][string]$Target = 'build',
    [ValidateSet('Release','Debug')][string]$Configuration = 'Release',
    [ValidateSet('both','kk','kks')][string]$GameType = 'both',
    [string]$GamePath
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$games = if ($GameType -eq 'both') { @('kk','kks') } else { @($GameType) }
if ($GamePath -and $GameType -eq 'both') { throw 'Specify a single GameType with GamePath.' }
$msbuild = Get-Command MSBuild.exe -ErrorAction SilentlyContinue
$dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
function Invoke-MSBuild([string]$project, [string[]]$arguments) {
    if ($msbuild) { & $msbuild.Source $project @arguments }
    elseif ($dotnet) { & $dotnet.Source msbuild $project @arguments }
    else { throw 'Install Visual Studio MSBuild or the .NET SDK.' }
    if ($LASTEXITCODE -ne 0) { throw "MSBuild failed: $project ($LASTEXITCODE)" }
}
function Get-Project([string]$game) {
    $prefix = $game.ToUpperInvariant()
    return ('src\KKStudioSocket.{0}\{0}.KKStudioSocket.csproj' -f $prefix)
}
function Invoke-Restore {
    foreach ($game in $games) {
        Invoke-MSBuild (Get-Project $game) @('/t:Restore','/nologo','/v:minimal')
    }
}
function Invoke-Build([string]$config) {
    foreach ($game in $games) {
        Invoke-MSBuild (Get-Project $game) @('/restore',"/p:Configuration=$config","/p:SolutionDir=$PSScriptRoot/",'/nologo','/v:minimal')
        & "$PSScriptRoot\scripts\Stage-Deployment.ps1" -GameType $game
    }
}
function Invoke-Clean {
    foreach ($p in @('bin','src\KKStudioSocket.KK\obj','src\KKStudioSocket.KKS\obj')) {
        if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Recurse -Force }
    }
}
function Get-GameInstallPath([string]$game) {
    if ($GamePath) { return $GamePath }
    $key = if ($game -eq 'kk') { 'HKCU:\Software\Illusion\koikatu\koikatu' } else { 'HKCU:\Software\Illusion\KoikatsuSunshine\KoikatsuSunshine' }
    $item = Get-ItemProperty -LiteralPath $key -Name INSTALLDIR -ErrorAction SilentlyContinue
    if ($item) { return $item.INSTALLDIR }
    throw "Game install path not found for $game. Specify -GamePath."
}
function Invoke-Deploy {
    foreach ($studioProcess in @(Get-Process -Name CharaStudio,CharaStudioSunshine -ErrorAction SilentlyContinue)) {
        $exited = $false
        try { $exited = $studioProcess.HasExited -and $studioProcess.HandleCount -eq 0 } catch {}
        $studioProcess.Dispose()
        if (-not $exited) { throw 'Close Studio before deployment.' }
    }
    foreach ($game in $games) {
        $gameRoot = Get-GameInstallPath $game
        $pluginRoot = Join-Path $gameRoot 'BepInEx\plugins'
        if (-not (Test-Path -LiteralPath $pluginRoot -PathType Container)) { throw "Missing BepInEx plugins: $pluginRoot" }
        $destination = Join-Path $pluginRoot 'KKStudioSocket'
        $plugin = '{0}_KKStudioSocket.dll' -f $game.ToUpperInvariant()
        $duplicate = @(Get-ChildItem -LiteralPath $pluginRoot -Recurse -Filter $plugin | Where-Object DirectoryName -ne $destination)
        if ($duplicate.Count) { throw "Duplicate plugin outside destination: $($duplicate.FullName -join ', ')" }
        & "$PSScriptRoot\scripts\Stage-Deployment.ps1" -GameType $game
        $stage = Join-Path $PSScriptRoot "bin\deploy\$game"
        $backup = Join-Path $gameRoot ("_AgentBackups\KKStudioSocket-deploy-" + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
        if (Test-Path -LiteralPath $destination) {
            New-Item -ItemType Directory -Path $backup -Force | Out-Null
            Copy-Item -LiteralPath $destination -Destination $backup -Recurse
        }
        New-Item -ItemType Directory -Path $destination -Force | Out-Null
        foreach ($name in @($plugin,'KKStudioSocket.Json.dll','websocket-sharp.dll')) {
            $source = Join-Path $stage $name
            $targetFile = Join-Path $destination $name
            Copy-Item -LiteralPath $source -Destination $targetFile -Force
            if ((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $targetFile).Hash) {
                throw "Deployment hash mismatch: $name. Backup: $backup"
            }
        }
        Write-Host "Deployed and verified: $destination"
    }
}
switch ($Target) {
    'help' { Write-Host 'Usage: .\build.ps1 [build|rebuild|all|clean|restore|deploy] [Release|Debug] [both|kk|kks] [-GamePath <directory>]' }
    'restore' { Invoke-Restore }
    'clean' { Invoke-Clean }
    'build' { Invoke-Build $Configuration }
    'rebuild' { Invoke-Clean; Invoke-Build $Configuration }
    'all' { Invoke-Clean; Invoke-Build Debug; Invoke-Build Release }
    'deploy' { Invoke-Build $Configuration; Invoke-Deploy }
}
