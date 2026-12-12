param([string]$InventoryPath,[string]$MatrixPath,[string]$EvidenceRoot)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
if(!$InventoryPath){$InventoryPath=Join-Path $root 'docs\plugin-inventory-current.csv'}
if(!$MatrixPath){$MatrixPath=Join-Path $root 'docs\coverage-matrix.csv'}
$audit=Join-Path $PSScriptRoot 'Measure-CoverageMatrix.ps1'
$refresh=Join-Path $PSScriptRoot 'Update-CoverageMatrix.ps1'
$work=Join-Path ([IO.Path]::GetTempPath()) ('KKStudioSocket_MatrixAudit_'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$count=0
function Assert-Test([bool]$condition,[string]$name){
    if(!$condition){throw "FAIL: $name"}
    $script:count++
    Write-Host "PASS: $name"
}
function Read-Audit([string]$path){
    & $audit -InventoryPath $InventoryPath -MatrixPath $path -EvidenceRoot $EvidenceRoot | ConvertFrom-Json
}
function Assert-Rejected($rows,[string]$message,[string]$name){
    $badPath=Join-Path $work 'invalid.csv'
    $rows | Export-Csv -LiteralPath $badPath -NoTypeInformation -Encoding UTF8
    $rejected=$false
    try{Read-Audit $badPath | Out-Null}catch{
        if($_.Exception.Message -notlike "*$message*"){throw}
        $rejected=$true
    }
    Assert-Test $rejected $name
}
try {
    $before=Read-Audit $MatrixPath
    $rows=@(Import-Csv -LiteralPath $MatrixPath)
    Assert-Test ($before.historicalMatrix.total -eq $rows.Count) 'historical-total-preserved'
    Assert-Test ($before.historicalMatrix.total -eq ($before.detailedRows.total+$before.inventoryOnlyRows+$before.pluginWideResidualRows)) 'disjoint-row-partition'
    Assert-Test ($before.historicalMatrix.pass -eq $before.detailedRows.pass) 'pass-count-not-inflated'
    Assert-Test ($before.inventoryGuidCount -eq ($before.inventoryOnlyRows+$before.pluginWideResidualRows)) 'inventory-representatives-complete'
    $copy=Join-Path $work 'matrix.csv'
    Copy-Item -LiteralPath $MatrixPath -Destination $copy
    & $refresh -InventoryPath $InventoryPath -MatrixPath $copy
    $after=Read-Audit $copy
    Assert-Test (($before | ConvertTo-Json -Depth 8 -Compress) -ceq ($after | ConvertTo-Json -Depth 8 -Compress)) 'refresh-keeps-audit-identical'
    $originalDetails=@($rows | Where-Object { $_.Scope -ne 'Plugin' -or $_.Window -or $_.Control -or $_.Function } | ConvertTo-Csv -NoTypeInformation)
    $afterDetails=@(Import-Csv -LiteralPath $copy | Where-Object { $_.Scope -ne 'Plugin' -or $_.Window -or $_.Control -or $_.Function } | ConvertTo-Csv -NoTypeInformation)
    Assert-Test (($originalDetails -join "`n") -ceq ($afterDetails -join "`n")) 'refresh-preserves-exact-detail-evidence'
    $hash=(Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash
    & $refresh -InventoryPath $InventoryPath -MatrixPath $copy
    Assert-Test ((Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash -ceq $hash) 'refresh-byte-idempotent'
    Assert-Rejected (@($rows)+@($rows[0])) 'Duplicate matrix identity' 'duplicate-row-rejected'
    $summary=@($rows | Where-Object {$_.Scope -ceq 'Plugin' -and -not ($_.Window -or $_.Control -or $_.Function)})[0]
    $extra=$summary.PSObject.Copy()
    $extra.Function='Synthetic plugin-wide residual'
    Assert-Rejected (@($rows)+@($extra)) 'Duplicate plugin-wide placeholder/residual' 'double-counted-representative-rejected'
    $stale=$summary.PSObject.Copy()
    $stale.Version='audit-stale'
    Assert-Rejected (@($rows|Where-Object { ![object]::ReferenceEquals($_,$summary) })+@($stale)) 'Stale or incorrectly qualified' 'stale-inventory-version-rejected'
    $pass=@($rows|Where-Object WebSocketStatus -ceq 'PASS')[0]
    $missing=$pass.PSObject.Copy()
    $missing.Evidence=''
    Assert-Rejected (@($rows|Where-Object { ![object]::ReferenceEquals($_,$pass) })+@($missing)) 'PASS row missing evidence' 'missing-pass-evidence-rejected'
    $missingFile=$pass.PSObject.Copy()
    $missingFile.Evidence=('evidence/nonexistent-audit-'+[Guid]::NewGuid().ToString('N')+'.jsonl')
    Assert-Rejected (@($rows|Where-Object { ![object]::ReferenceEquals($_,$pass) })+@($missingFile)) 'Missing PASS evidence file' 'missing-evidence-file-rejected'
    $outside=$pass.PSObject.Copy()
    $outside.Evidence='../AGENTS.md'
    Assert-Rejected (@($rows|Where-Object { ![object]::ReferenceEquals($_,$pass) })+@($outside)) 'PASS evidence path outside root' 'outside-evidence-root-rejected'
    Assert-Rejected (@($rows|Where-Object { ![object]::ReferenceEquals($_,$summary) })) 'Missing or duplicate inventory representative' 'missing-inventory-representative-rejected'
    Write-Host "Coverage matrix regression PASS: $count assertion groups"
} finally {
    # Only remove the exact directory created above for this test.
    Remove-Item -LiteralPath $work -Recurse -Force
}
