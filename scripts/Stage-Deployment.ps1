param(
    [Parameter(Mandatory=$true)][ValidateSet('kk','kks')][string]$GameType
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$prefix = $GameType.ToUpperInvariant()
$assetsPath = Join-Path $root "src\KKStudioSocket.$prefix\obj\project.assets.json"
$assets = Get-Content -LiteralPath $assetsPath -Raw | ConvertFrom-Json
function Get-PackageFile([string]$relativePath) {
    foreach ($folder in $assets.packageFolders.PSObject.Properties.Name) {
        $file = Join-Path $folder $relativePath
        if (Test-Path -LiteralPath $file -PathType Leaf) { return $file }
    }
    throw "Required package file not found: $relativePath. Restore first."
}
$cecil = Get-PackageFile 'mono.cecil\0.11.6\lib\net40\Mono.Cecil.dll'
if (-not ('Mono.Cecil.AssemblyDefinition' -as [type])) { Add-Type -Path $cecil }
$jsonSource = Get-PackageFile 'json.net.unity3d\9.0.1\lib\net35\Newtonsoft.Json.dll'
$wsSource = Get-PackageFile 'websocketsharp\1.0.3-rc11\lib\websocket-sharp.dll'
$pluginName = '{0}_KKStudioSocket.dll' -f $prefix
$pluginSource = Join-Path $root "bin\$pluginName"
$stage = Join-Path $root "bin\deploy\$GameType"
New-Item -ItemType Directory -Path $stage -Force | Out-Null
$json = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($jsonSource)
$plugin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($pluginSource)
try {
    if ($json.Name.HasPublicKey) { throw 'Unexpected strong-named JSON dependency.' }
    $refs = @($plugin.MainModule.AssemblyReferences | Where-Object Name -eq 'Newtonsoft.Json')
    if ($refs.Count -ne 1 -or $refs[0].Version -ne $json.Name.Version) {
        throw 'JSON dependency identity does not match compiler reference.'
    }
    $json.Name.Name = 'KKStudioSocket.Json'
    $json.MainModule.Name = 'KKStudioSocket.Json.dll'
    $refs[0].Name = 'KKStudioSocket.Json'
    $json.Write((Join-Path $stage 'KKStudioSocket.Json.dll'))
    $plugin.Write((Join-Path $stage $pluginName))
} finally {
    $json.Dispose()
    $plugin.Dispose()
}
Copy-Item -LiteralPath $wsSource -Destination (Join-Path $stage 'websocket-sharp.dll') -Force
$check = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $stage $pluginName))
try {
    if (@($check.MainModule.AssemblyReferences | Where-Object Name -eq 'KKStudioSocket.Json').Count -ne 1 -or
        @($check.MainModule.AssemblyReferences | Where-Object Name -eq 'Newtonsoft.Json').Count -ne 0) {
        throw 'Staged assembly failed dependency isolation verification.'
    }
} finally { $check.Dispose() }
Write-Host "Staged isolated deployment: $stage"
