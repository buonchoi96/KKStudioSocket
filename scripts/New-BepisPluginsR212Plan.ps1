param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [Parameter(Mandatory=$true)][string]$PackageDirectory,
    [Parameter(Mandatory=$true)][string]$PatchedVideoExport,
    [Parameter(Mandatory=$true)][string]$OutputPath
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$stage=(Join-Path $root 'bin\updates').TrimEnd('\')+'\'
$package=(Resolve-Path -LiteralPath $PackageDirectory).Path
$compat=(Resolve-Path -LiteralPath $PatchedVideoExport).Path
$game=(Resolve-Path -LiteralPath $GamePath).Path
$out=if([IO.Path]::IsPathRooted($OutputPath)){$OutputPath}else{Join-Path (Get-Location).Path $OutputPath}
$out=[IO.Path]::GetFullPath($out)
if(!$package.StartsWith($stage,[StringComparison]::OrdinalIgnoreCase) -or !$compat.StartsWith($stage,[StringComparison]::OrdinalIgnoreCase)){
    throw 'Candidate binaries must be in the repository staging directory.'
}
if(!$out.StartsWith((Join-Path $root 'bin').TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $out)){
    throw 'Output must be a new file under repository bin.'
}
$pins=@(Import-Csv -LiteralPath (Join-Path $PSScriptRoot 'BepisPlugins-r21.2-pins.csv'))
if($pins.Count -ne 10 -or @($pins|Group-Object RelativeTarget|Where-Object Count -gt 1).Count){throw 'Invalid pinned bundle.'}
$plan=@(foreach($pin in $pins){
    $source=if($pin.RelativeTarget -eq 'BepInEx\plugins\VideoExport.dll'){$compat}else{Join-Path $package $pin.RelativeTarget}
    $target=Join-Path $game $pin.RelativeTarget
    if(!(Test-Path -LiteralPath $source -PathType Leaf) -or !(Test-Path -LiteralPath $target -PathType Leaf)){
        throw "Missing source or target: $($pin.RelativeTarget)"
    }
    if((Get-FileHash -LiteralPath $source).Hash -ne $pin.After -or (Get-FileHash -LiteralPath $target).Hash -ne $pin.Before){
        throw "Pinned source or installed target hash mismatch: $($pin.RelativeTarget)"
    }
    [pscustomobject]@{Operation='copy';Package='BepisPlugins-r21.2-coupled';Source=$source;Target=$target;Before=$pin.Before;After=$pin.After}
})
# Read-only until all ten entries have been checked.
New-Item -ItemType Directory -Path (Split-Path $out -Parent) -Force | Out-Null
$plan|Export-Csv -LiteralPath $out -NoTypeInformation -Encoding UTF8
Write-Host "Prepared $($plan.Count) exact hash-pinned operations; no game files modified: $out"