param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [string]$InventoryPath,
    [string]$ReportPath,
    [switch]$AllInstalledDependencies
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $InventoryPath) { $InventoryPath = Join-Path $root 'docs\plugin-inventory-current.csv' }
if (-not $ReportPath) { $ReportPath = Join-Path $root 'docs\dependency-member-audit.csv' }
$cecil = Join-Path $env:USERPROFILE '.nuget\packages\mono.cecil\0.11.6\lib\net40\Mono.Cecil.dll'
if (-not ('Mono.Cecil.AssemblyDefinition' -as [type])) { Add-Type -Path $cecil }
$g = [IO.Path]::GetFullPath($GamePath).TrimEnd('\')
$inventory = @(Import-Csv -LiteralPath $InventoryPath)
$managed = Join-Path $g 'CharaStudio_Data\Managed'
$pluginDir = Join-Path $g 'BepInEx\plugins'
$coreDir = Join-Path $g 'BepInEx\core'
# Only audit specific updated dependencies. This is a static compatibility check, not a runtime coverage test.
$names = @('KKAPI','KKABMX','KK_OverlayMods','MoreAccessories','KK_BrowserFolders',
    'ConfigurationManager','ExtensibleSaveFormat','Sideloader','Screencap',
    'RuntimeUnityEditor.Core','XUnity.Common','XUnity.ResourceRedirector',
    'XUnity.AutoTranslator.Plugin.Core','Timeline','KKPE','NodesConstraints','KKUS',
    'KK_MaterialEditor','BepInEx.MessageCenter','KKStudioSocket.Json')
$paths = @{}
$duplicates = @{}
foreach ($file in Get-ChildItem -LiteralPath $coreDir,$pluginDir -Recurse -Filter '*.dll') {
    if ($file.FullName -match '\\Translators\\FullNET\\') { continue }
    try { $identity = [Reflection.AssemblyName]::GetAssemblyName($file.FullName) }
    catch { continue }
    if ($AllInstalledDependencies -or $identity.Name -in $names) {
        if ($paths.ContainsKey($identity.Name)) {
            $duplicates[$identity.Name] = @($paths[$identity.Name]) + @($duplicates[$identity.Name]) + @($file.FullName)
        } else { $paths[$identity.Name] = $file.FullName }
    }
}
if ($AllInstalledDependencies) { $names = @($paths.Keys) }
$resolver = New-Object Mono.Cecil.DefaultAssemblyResolver
$resolver.AddSearchDirectory($managed)
$resolver.AddSearchDirectory($coreDir)
foreach ($dir in @($paths.Values | ForEach-Object { Split-Path $_ -Parent } | Sort-Object -Unique)) { $resolver.AddSearchDirectory($dir) }
$reader = New-Object Mono.Cecil.ReaderParameters
$reader.AssemblyResolver = $resolver
$results = New-Object 'System.Collections.Generic.List[object]'
try {
    foreach ($file in Get-ChildItem -LiteralPath $pluginDir -Recurse -Filter '*.dll' | Where-Object FullName -notmatch '\\Translators\\FullNET\\') {
        try { $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file.FullName,$reader) } catch { continue }
        try {
            $relative = $file.FullName.Substring($g.Length+1)
            $definitions = @($inventory | Where-Object Assembly -eq $relative)
            $scope = if (@($definitions | Where-Object RuntimeLoad -eq 'OBSERVED').Count) { 'LIVE_PLUGIN_ASSEMBLY' } elseif ($definitions.Count) { 'NON_STUDIO_OR_NOT_LOADED' } else { 'LIBRARY' }
            $refs = @($assembly.MainModule.GetMemberReferences() | Where-Object {
                $_.DeclaringType.Scope -and $_.DeclaringType.Scope.Name -in $names
            })
            foreach ($group in $refs | Group-Object { $_.DeclaringType.Scope.Name }) {
                $dependency = $group.Name
                $bad = New-Object 'System.Collections.Generic.List[string]'
                $status = 'RESOLVED'
                if (-not $paths.ContainsKey($dependency)) { $status = 'TARGET_NOT_FOUND' }
                elseif ($duplicates.ContainsKey($dependency)) { $status = 'AMBIGUOUS_TARGET' }
                else {
                    foreach ($reference in $group.Group) {
                        try {
                            $resolved = $reference.Resolve()
                            if (-not $resolved) { $bad.Add($reference.FullName) }
                            elseif ($resolved.Module.Assembly.Name.Name -ne $dependency) {
                                # Inherited members may be declared in another assembly. Resolution alone is sufficient.
                                continue
                            } elseif ([IO.Path]::GetFullPath($resolved.Module.FileName) -ne [IO.Path]::GetFullPath($paths[$dependency])) {
                                $bad.Add('RESOLVED_FROM_UNEXPECTED_PATH: '+$reference.FullName)
                            }
                        } catch { $bad.Add($reference.FullName+' : '+$_.Exception.GetBaseException().Message) }
                    }
                    if ($bad.Count) { $status = 'UNRESOLVED_MEMBERS' }
                }
                $results.Add([pscustomobject]@{
                    Consumer=$relative; ConsumerScope=$scope; Dependency=$dependency
                    References=$group.Count; Unresolved=$bad.Count; Status=$status
                    Target=if ($paths.ContainsKey($dependency)) { $paths[$dependency].Substring($g.Length+1) } else { '' }
                    Evidence=($bad -join ' | ')
                })
            }
        } finally { $assembly.Dispose() }
    }
} finally { $resolver.Dispose() }
$results | Sort-Object Consumer,Dependency | Export-Csv -LiteralPath $ReportPath -NoTypeInformation -Encoding UTF8
Write-Host "Consumer/dependency pairs: $($results.Count)"
$results | Group-Object Status | Select-Object Name,Count | Format-Table -AutoSize
$results | Where-Object Status -ne 'RESOLVED' | Select-Object Consumer,ConsumerScope,Dependency,Status,Unresolved | Format-Table -AutoSize
