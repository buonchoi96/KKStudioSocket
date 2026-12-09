param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [string]$OutputPath,
    [string]$RegistryPath
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $OutputPath) { $OutputPath = Join-Path $root 'docs\plugin-inventory-current.csv' }
$cecil = Join-Path $GamePath 'BepInEx\core\Mono.Cecil.dll'
if (-not ('Mono.Cecil.AssemblyDefinition' -as [type])) { Add-Type -Path $cecil }
function Get-AllTypes($types) {
    foreach ($type in $types) {
        $type
        if ($type.HasNestedTypes) { Get-AllTypes $type.NestedTypes }
    }
}
function Normalize-LoadKey([string]$key) {
    if ($key -match '^(.*) ([0-9]+(?:\.[0-9]+)+)$') {
        $name = $Matches[1]
        $version = [Version]$Matches[2]
        return "$name $version"
    }
    return $key
}
$registry = $null
if ($RegistryPath) {
    $registry = @{}
    foreach ($entry in (Get-Content -LiteralPath $RegistryPath -Raw | ConvertFrom-Json)) {
        if ($registry.ContainsKey($entry.guid)) { throw "Duplicate runtime GUID: $($entry.guid)" }
        $registry[$entry.guid] = $entry
    }
}
$loaded = @{}
$log = Join-Path $GamePath 'BepInEx\LogOutput.log'
if (Test-Path -LiteralPath $log) {
    foreach ($line in Get-Content -LiteralPath $log) {
        if ($line -match 'Loading \[(.+)\]') { $loaded[(Normalize-LoadKey $Matches[1])] = $true }
    }
}
$items = @(foreach ($file in Get-ChildItem (Join-Path $GamePath 'BepInEx\plugins') -Recurse -Filter '*.dll') {
    try { $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file.FullName) }
    catch { Write-Warning "Skipping non-managed or unreadable assembly $($file.FullName): $_"; continue }
    try {
        foreach ($type in Get-AllTypes $assembly.MainModule.Types) {
            foreach ($attr in @($type.CustomAttributes | Where-Object { $_.AttributeType.FullName -eq 'BepInEx.BepInPlugin' })) {
                $guid = [string]$attr.ConstructorArguments[0].Value
                $name = [string]$attr.ConstructorArguments[1].Value
                $version = [string]$attr.ConstructorArguments[2].Value
                $deps = @($type.CustomAttributes | Where-Object {$_.AttributeType.FullName -eq 'BepInEx.BepInDependency'} | ForEach-Object {
                    ($_.ConstructorArguments | ForEach-Object { [string]$_.Value }) -join ':'
                })
                $processes = @($type.CustomAttributes | Where-Object {$_.AttributeType.FullName -eq 'BepInEx.BepInProcess'} | ForEach-Object { $_.ConstructorArguments[0].Value })
                $runtimeState = 'UNVERIFIED'
                $enabled = ''
                if ($null -ne $registry) {
                    $runtimeState = 'NOT_LOADED'
                    if ($registry.ContainsKey($guid)) {
                        $entry = $registry[$guid]
                        if ($entry.assembly -eq $file.Name -and $entry.pluginType -eq $type.FullName.Replace('/','+') -and
                            (Normalize-LoadKey "$name $version") -eq (Normalize-LoadKey "$($entry.name) $($entry.version)")) {
                            $runtimeState = 'OBSERVED'
                            $enabled = [string]$entry.enabled
                        }
                    }
                } elseif ($loaded.ContainsKey((Normalize-LoadKey "$name $version"))) {
                    $runtimeState = 'LOG_MATCH'
                }
                [pscustomobject]@{
                    Guid=$guid; Name=$name; Version=$version
                    Assembly=$file.FullName.Substring($GamePath.TrimEnd('\','/').Length+1)
                    Type=$type.FullName; Dependencies=($deps -join ';'); Processes=($processes -join ';')
                    RuntimeLoad=$runtimeState; RuntimeEnabled=$enabled
                    UICoverage='UNMAPPED'
                }
            }
        }
    } finally { $assembly.Dispose() }
})
$items | Sort-Object Guid,Assembly,Type | Export-Csv -LiteralPath $OutputPath -NoTypeInformation -Encoding UTF8
Write-Host "Definitions: $($items.Count); unique GUIDs: $(@($items.Guid | Sort-Object -Unique).Count); exact live registry matches: $(@($items | Where-Object RuntimeLoad -eq 'OBSERVED').Count)"
