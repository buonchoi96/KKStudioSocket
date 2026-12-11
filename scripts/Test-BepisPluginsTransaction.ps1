param(
    [Parameter(Mandatory=$true)][string]$InstalledGamePath,
    [Parameter(Mandatory=$true)][string]$EvidencePath
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$fixture=Join-Path $root ('bin\transaction-test-bepis-'+[Guid]::NewGuid().ToString('N'))
$pins=@(Import-Csv (Join-Path $PSScriptRoot 'BepisPlugins-r21.2-pins.csv'))
$helper=Join-Path $PSScriptRoot 'Apply-PluginTransaction.ps1'
$stage=Join-Path $root 'bin\updates\rev89-BepisPlugins-r21.2\files'
$compat=Join-Path $root 'bin\updates\rev89-BepisPlugins-r21.2-compat\VideoExport.dll'
$results=New-Object 'System.Collections.Generic.List[object]'
function Record($name) {
    $results.Add([pscustomobject]@{test=$name;status='PASS'})
    Write-Host "PASS $name"
}
function Hash([string]$path){(Get-FileHash -LiteralPath $path).Hash}
function Verify-State([string]$column) {
    foreach($pin in $pins) {
        if((Hash (Join-Path $fixture $pin.RelativeTarget)) -ne $pin.$column){throw "Fixture state differs: $($pin.RelativeTarget) $column"}
        if((Hash (Join-Path $InstalledGamePath $pin.RelativeTarget)) -ne $pin.Before){throw 'Installed game changed'}
    }
}
function Reject($name,$pattern,[scriptblock]$operation) {
    $message=''
    try { & $operation } catch { $message=$_.Exception.Message }
    if($message -notmatch $pattern){throw "Expected rejection $name, got $message"}
    Record $name
}
$plan=@(foreach($pin in $pins) {
    $original=Join-Path $InstalledGamePath $pin.RelativeTarget
    $target=Join-Path $fixture $pin.RelativeTarget
    $source=if($pin.RelativeTarget -eq 'BepInEx\plugins\VideoExport.dll'){$compat}else{Join-Path $stage $pin.RelativeTarget}
    if((Hash $original) -ne $pin.Before -or (Hash $source) -ne $pin.After){throw 'Fixture provenance differs'}
    New-Item -ItemType Directory -Path (Split-Path $target -Parent) -Force|Out-Null
    Copy-Item -LiteralPath $original -Destination $target
    [pscustomobject]@{Operation='copy';Package='BepisPlugins-r21.2-coupled';Source=$source;Target=$target;Before=$pin.Before;After=$pin.After}
})
$planPath=Join-Path $fixture 'plan.csv'
$plan|Export-Csv $planPath -NoTypeInformation -Encoding UTF8
$batch='rev90-fixture-'+[Guid]::NewGuid().ToString('N').Substring(0,8)
try {
    Verify-State Before
    Record 'exact_fixture_and_staged_hashes'
    Reject 'patcher_requires_explicit_opt_in' 'outside allowed plugin/core directories' {
        & $helper -GamePath $fixture -Batch $batch -PlanPath $planPath
    }
    Verify-State Before
    $partial=Join-Path $fixture 'partial.csv'
    $plan[0..8]|Export-Csv $partial -NoTypeInformation -Encoding UTF8
    Reject 'partial_bundle_rejected' 'complete reviewed' {
        & $helper -GamePath $fixture -Batch $batch -PlanPath $partial -BepisPluginsR212
    }
    Verify-State Before
    $wrong=Join-Path $fixture 'wrong.csv'
    $tampered=@(Import-Csv $planPath)
    $tampered[0].After='0'*64
    $tampered|Export-Csv $wrong -NoTypeInformation -Encoding UTF8
    Reject 'unreviewed_digest_rejected' 'Unreviewed BepisPlugins bundle entry' {
        & $helper -GamePath $fixture -Batch $batch -PlanPath $wrong -BepisPluginsR212
    }
    Verify-State Before
    $tampered=@(Import-Csv $planPath)
    $patcher=$tampered|Where-Object Target -match 'patchers'
    $patcher.Target=Join-Path $fixture 'BepInEx\patchers\Unreviewed.dll'
    $tampered|Export-Csv $wrong -NoTypeInformation -Encoding UTF8
    Reject 'arbitrary_patcher_rejected' 'outside allowed plugin/core directories' {
        & $helper -GamePath $fixture -Batch $batch -PlanPath $wrong -BepisPluginsR212
    }
    Verify-State Before
    & $helper -GamePath $fixture -Batch $batch -PlanPath $planPath -BepisPluginsR212
    Verify-State After
    Record 'coupled_ten_dll_deploy'
    $marker=Join-Path $root "bin\transaction-$batch-manifest.txt"
    $manifest=(Get-Content -LiteralPath $marker -Raw).Trim()
    $decoded=Get-Content -LiteralPath $manifest -Raw|ConvertFrom-Json
    $entries=@($decoded)
    if($entries.Count -ne 10 -or @($entries|Where-Object {(Hash $_.Backup) -ne $_.Before}).Count){throw 'Backup validation failed'}
    Record 'all_ten_backup_hashes'
    Reject 'rollback_requires_explicit_opt_in' 'outside allowed plugin/core directories' {
        & $helper -GamePath $fixture -Batch $batch -RollbackManifest $manifest
    }
    Verify-State After
    $partialManifest=Join-Path $fixture 'partial.json'
    ConvertTo-Json -InputObject @($entries[0..8]) -Depth 4|Set-Content $partialManifest -Encoding UTF8
    Reject 'partial_rollback_rejected' 'complete reviewed' {
        & $helper -GamePath $fixture -Batch $batch -RollbackManifest $partialManifest -BepisPluginsR212
    }
    Verify-State After
    $drift=$entries[0]
    [IO.File]::AppendAllText($drift.Target,'fixture drift')
    Reject 'rollback_rejects_changed_target' 'Refusing to overwrite a changed target' {
        & $helper -GamePath $fixture -Batch $batch -RollbackManifest $manifest -BepisPluginsR212
    }
    foreach($entry in $entries|Where-Object Target -ne $drift.Target){if((Hash $entry.Target) -ne $entry.After){throw 'Rollback partially wrote files'}}
    Copy-Item -LiteralPath $drift.Source -Destination $drift.Target -Force
    Verify-State After
    & $helper -GamePath $fixture -Batch $batch -RollbackManifest $manifest -BepisPluginsR212
    Verify-State Before
    Record 'coupled_ten_dll_rollback'
    & $helper -GamePath $fixture -Batch $batch -RollbackManifest $manifest -BepisPluginsR212
    Verify-State Before
    Record 'rollback_idempotence'
    Record 'installed_game_unchanged'
} finally {
    $report=[pscustomobject]@{Fixture=$fixture;Passed=$results.Count;Results=@($results.ToArray());ActualGameMutation=$false}
    $report|ConvertTo-Json -Depth 5|Set-Content -LiteralPath $EvidencePath -Encoding UTF8
}