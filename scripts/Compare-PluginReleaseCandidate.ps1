param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [Parameter(Mandatory=$true)][string[]]$CandidateDirectories,
    [Parameter(Mandatory=$true)][string]$ReportPath
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$stage = [IO.Path]::GetFullPath((Join-Path $root 'bin\updates')).TrimEnd('\')+'\'
$gameRoot = [IO.Path]::GetFullPath($GamePath).TrimEnd('\')
$inventory = @(Import-Csv -LiteralPath (Join-Path $root 'docs\plugin-inventory-current.csv'))
$cecil = Join-Path $env:USERPROFILE '.nuget\packages\mono.cecil\0.11.6\lib\net40\Mono.Cecil.dll'
if (-not ('Mono.Cecil.AssemblyDefinition' -as [type])) { Add-Type -Path $cecil }
function Types($types) {
    foreach ($t in $types) { $t; if ($t.HasNestedTypes) { Types $t.NestedTypes } }
}
function VersionKey([string]$value) {
    $v = [Version]$value
    return [Version]::new($v.Major,$v.Minor,[Math]::Max(0,$v.Build),[Math]::Max(0,$v.Revision))
}
function PluginDefinitions([string]$path) {
    $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($path)
    try {
        foreach ($t in Types $assembly.MainModule.Types) {
            foreach ($attr in @($t.CustomAttributes | Where-Object {$_.AttributeType.FullName -eq 'BepInEx.BepInPlugin'})) {
                [pscustomobject]@{
                    Guid=[string]$attr.ConstructorArguments[0].Value
                    Name=[string]$attr.ConstructorArguments[1].Value
                    Version=[string]$attr.ConstructorArguments[2].Value
                    Processes=(@($t.CustomAttributes | Where-Object {$_.AttributeType.FullName -eq 'BepInEx.BepInProcess'} | ForEach-Object {[string]$_.ConstructorArguments[0].Value}) | Sort-Object -Unique) -join ';'
                    Type=$t.FullName
                }
            }
        }
    } finally { $assembly.Dispose() }
}
$rows = @(foreach ($dir in $CandidateDirectories) {
    $directory = (Resolve-Path -LiteralPath $dir).Path.TrimEnd('\')+'\'
    if (-not $directory.StartsWith($stage,[StringComparison]::OrdinalIgnoreCase)) { throw "Candidate directory outside staging area: $directory" }
    $package = $directory.Substring($stage.Length).TrimEnd('\')
    foreach ($file in Get-ChildItem -LiteralPath $directory -Recurse -Filter '*.dll') {
        try { $defs = @(PluginDefinitions $file.FullName) } catch { continue }
        if (-not $defs.Count) { continue }
        $candidateGuids = @($defs.Guid | Sort-Object -Unique)
        $matches = @($inventory | Where-Object {$_.Guid -in $candidateGuids})
        $targets = @($matches.Assembly | Sort-Object -Unique)
        $target = ''
        $before = ''
        $after = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        $decision = 'MANUAL_REVIEW'
        $reason = ''
        if ($targets.Count -eq 0) { $decision='NOT_INSTALLED'; $reason='No matching installed plugin GUID; defer new plugins to Phase 3.' }
        elseif ($targets.Count -ne 1) { $reason='Candidate GUIDs correspond to multiple installed assemblies.' }
        else {
            $target = Join-Path $gameRoot $targets[0]
            $current = @($inventory | Where-Object Assembly -eq $targets[0])
            $before = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash
            if (@(Compare-Object @($current.Guid | Sort-Object -Unique) $candidateGuids -CaseSensitive).Count) { $reason='Plugin GUID set changed.' }
            elseif ([IO.Path]::GetFileName($target) -ne $file.Name) { $reason='Assembly filename changed; migration review required.' }
            elseif ($before -eq $after) { $decision='HASH_MATCH'; $reason='Exact binary match.' }
            else {
                $older = $false; $newer = $false; $changed = $false
                foreach ($candidate in $defs) {
                    $old = @($current | Where-Object Guid -ceq $candidate.Guid)
                    if ($old.Count -ne 1) { $changed=$true; continue }
                    try {
                        $a=VersionKey $old[0].Version; $b=VersionKey $candidate.Version
                        if ($b -lt $a) {$older=$true}
                        if ($b -gt $a) {$newer=$true}
                    } catch { $changed=$true }
                    $processes = (@($old[0].Processes -split ';' | Where-Object {$_} | Sort-Object -Unique) -join ';')
                    if ($processes -ne $candidate.Processes -or $old[0].Type -ne $candidate.Type) { $changed=$true }
                }
                if ($older) { $decision='DOWNGRADE_REVIEW'; $reason='At least one installed plugin version exceeds the candidate.' }
                elseif ($changed) { $reason='Process filter, plugin type, or version format differs.' }
                elseif ($newer) { $decision='UPGRADE_CANDIDATE'; $reason='Identity matched; dependency/API and release provenance still require verification.' }
                else { $decision='SAME_VERSION_DIFFERENT_HASH'; $reason='Review local modifications before replacement.' }
            }
        }
        [pscustomobject]@{
            Package=$package;File=$file.Name;Source=$file.FullName;Target=$target
            Guids=($candidateGuids -join ';')
            CurrentVersions=(@($matches | ForEach-Object {"$($_.Guid)=$($_.Version)"}) -join ';')
            CandidateVersions=(@($defs | ForEach-Object {"$($_.Guid)=$($_.Version)"}) -join ';')
            Before=$before;After=$after;Decision=$decision;Reason=$reason
        }
    }
})
$rows | Sort-Object Package,File | Export-Csv -LiteralPath $ReportPath -NoTypeInformation -Encoding UTF8
$rows | Group-Object Decision | Select-Object Name,Count | Format-Table -AutoSize
Write-Host 'Read-only candidate comparison. No files in the game were modified.'
