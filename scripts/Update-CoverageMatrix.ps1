param(
    [string]$InventoryPath,
    [string]$MatrixPath
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $InventoryPath) { $InventoryPath = Join-Path $root 'docs\plugin-inventory-current.csv' }
if (-not $MatrixPath) { $MatrixPath = Join-Path $root 'docs\coverage-matrix.csv' }
$inventory = Import-Csv -LiteralPath $InventoryPath
$previous = @()
if (Test-Path -LiteralPath $MatrixPath) { $previous = @(Import-Csv -LiteralPath $MatrixPath) }
# Replace only plugin-summary rows. Preserve individual controls, functions and historical evidence.
$details = @($previous | Where-Object { $_.Scope -ne 'Plugin' -or $_.Window -or $_.Control -or $_.Function })
# A plugin-wide UNMAPPED residual replaces its inventory-only placeholder.
# Preserve the existing explicit residual and do not recreate a duplicate denominator row.
$residualGuids = @($details | Where-Object {
    $_.Scope -ceq 'Plugin' -and -not $_.Window -and -not $_.Control -and
    $_.Function -and $_.WebSocketStatus -ceq 'UNMAPPED'
} | Select-Object -ExpandProperty Guid -Unique)
$summary = @(foreach ($p in $inventory) {
    if ($p.Guid -cin $residualGuids) { continue }
    [pscustomobject]@{
        Scope='Plugin';Guid=$p.Guid;Component=$p.Name;Version=$p.Version
        Window='';Control='';Function=''
        RuntimeEvidence=$p.RuntimeLoad;WebSocketStatus='UNMAPPED'
        Evidence='plugin-inventory-current.csv'
    }
})
@($summary + $details) | Export-Csv -LiteralPath $MatrixPath -NoTypeInformation -Encoding UTF8
Write-Host "Updated $($summary.Count) plugin summary rows; preserved $($details.Count) detailed rows."
