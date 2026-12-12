param(
    [string]$InventoryPath,
    [string]$MatrixPath,[string]$EvidenceRoot
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $InventoryPath) { $InventoryPath = Join-Path $root 'docs\plugin-inventory-current.csv' }
if (-not $MatrixPath) { $MatrixPath = Join-Path $root 'docs\coverage-matrix.csv' }
if (-not $EvidenceRoot) { $EvidenceRoot = Join-Path $root 'docs' }
$evidenceDirectory = (Resolve-Path -LiteralPath $EvidenceRoot).Path.TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar
$inventory = @(Import-Csv -LiteralPath $InventoryPath)
$matrix = @(Import-Csv -LiteralPath $MatrixPath)
if (!$inventory.Count -or !$matrix.Count) { throw 'Empty inventory or matrix' }
$inventoryColumns = @('Guid','Version','RuntimeLoad')
$matrixColumns = @('Scope','Guid','Component','Version','Window','Control','Function','RuntimeEvidence','WebSocketStatus','Evidence')
foreach ($column in $inventoryColumns) {
    if ($column -cnotin $inventory[0].PSObject.Properties.Name) { throw "Missing inventory column: $column" }
}
foreach ($column in $matrixColumns) {
    if ($column -cnotin $matrix[0].PSObject.Properties.Name) { throw "Missing matrix column: $column" }
}
if (@($inventory | Where-Object { !$_.Guid }).Count) { throw 'Blank inventory GUID' }
if (@($inventory | Group-Object Guid -CaseSensitive | Where-Object Count -gt 1).Count) { throw 'Duplicate inventory GUID' }
$duplicates = @($matrix | Group-Object -CaseSensitive -Property {
    ConvertTo-Json -InputObject @($_.Scope,$_.Guid,$_.Window,$_.Control,$_.Function) -Compress
} | Where-Object Count -gt 1)
if ($duplicates.Count) { throw 'Duplicate matrix identity' }
if (@($matrix | Where-Object { $_.Scope -cnotin @('Native','Plugin','Protocol') -or
    $_.WebSocketStatus -cnotin @('PASS','UNMAPPED','UNIMPLEMENTED','IMPLEMENTED_UNVERIFIED') }).Count) {
    throw 'Unknown scope or status'
}
if (@($matrix | Where-Object { $_.WebSocketStatus -ceq 'PASS' -and
    ([string]::IsNullOrWhiteSpace($_.Evidence) -or [string]::IsNullOrWhiteSpace($_.RuntimeEvidence)) }).Count) {
    throw 'PASS row missing evidence reference'
}
# Evidence references are docs-relative paths, optionally followed by a test anchor.
# Check existence only; this cannot attest the content or replay a runtime test.
$evidenceFiles = @($matrix | Where-Object WebSocketStatus -CEQ 'PASS' | ForEach-Object {
    $_.Evidence -split ';' | ForEach-Object { ($_ -split '#',2)[0].Trim() }
} | Sort-Object -Unique -CaseSensitive)
foreach ($reference in $evidenceFiles) {
    if (!$reference -or [IO.Path]::IsPathRooted($reference)) {
        throw "Invalid PASS evidence path: $reference"
    }
    $full = [IO.Path]::GetFullPath((Join-Path $evidenceDirectory $reference))
    if (!$full.StartsWith($evidenceDirectory,[StringComparison]::OrdinalIgnoreCase)) {
        throw "PASS evidence path outside root: $reference"
    }
    if (!(Test-Path -LiteralPath $full -PathType Leaf)) { throw "Missing PASS evidence file: $reference" }
}
$summary = @($matrix | Where-Object {
    $_.Scope -ceq 'Plugin' -and -not ($_.Window -or $_.Control -or $_.Function)
})
$residual = @($matrix | Where-Object {
    $_.Scope -ceq 'Plugin' -and -not ($_.Window -or $_.Control) -and $_.Function -and
    $_.WebSocketStatus -ceq 'UNMAPPED'
})
$detail = @($matrix | Where-Object {
    $_.Scope -cne 'Plugin' -or $_.Window -or $_.Control -or
    ($_.Function -and $_.WebSocketStatus -cne 'UNMAPPED')
})
if ($matrix.Count -ne ($summary.Count + $residual.Count + $detail.Count)) {
    throw 'Coverage partition mismatch'
}
$represented = @($summary + $residual)
if (@($represented | Group-Object Guid -CaseSensitive | Where-Object Count -gt 1).Count) {
    throw 'Duplicate plugin-wide placeholder/residual'
}
foreach ($p in $inventory) {
    $match = @($represented | Where-Object Guid -CEQ $p.Guid)
    if ($match.Count -ne 1) { throw "Missing or duplicate inventory representative: $($p.Guid)" }
    if ($match[0].Version -cne $p.Version -or $match[0].RuntimeEvidence -cne $p.RuntimeLoad -or
        $match[0].WebSocketStatus -cne 'UNMAPPED') {
        throw "Stale or incorrectly qualified inventory representative: $($p.Guid)"
    }
}
if (@($represented | Where-Object Guid -CNotIn @($inventory.Guid)).Count) {
    throw 'Inventory representative has no current inventory GUID'
}
function Counts($rows) {
    $rows = @($rows)
    $pass = @($rows | Where-Object WebSocketStatus -CEQ 'PASS').Count
    [ordered]@{total=$rows.Count;pass=$pass;remaining=($rows.Count-$pass);
        percent=if($rows.Count){[Math]::Round(100.0*$pass/$rows.Count,4)}else{$null}}
}
$detailGuids = @($detail | Where-Object Scope -CEQ 'Plugin' | Select-Object -ExpandProperty Guid -Unique)
$missingDetail = @($represented | Where-Object Guid -CNotIn $detailGuids)
$result = [ordered]@{
    schemaVersion=1
    historicalMatrix=Counts $matrix
    detailedRows=Counts $detail
    inventoryOnlyRows=$summary.Count
    pluginWideResidualRows=$residual.Count
    uniquePassEvidenceFiles=$evidenceFiles.Count
    inventoryGuidCount=$inventory.Count
    inventoryGuidsWithoutDetailedRows=$missingDetail.Count
    withoutDetailedRowsByRuntime=@($missingDetail | Group-Object RuntimeEvidence | Sort-Object Name | ForEach-Object {
        [ordered]@{state=$_.Name;count=$_.Count}
    })
    scopes=@($matrix | Group-Object Scope | Sort-Object Name | ForEach-Object {
        $scopeName=$_.Name
        [ordered]@{scope=$scopeName;historical=Counts $_.Group;
            detailed=Counts @($detail | Where-Object Scope -CEQ $scopeName)}
    })
    statusCounts=@($matrix | Group-Object Scope,WebSocketStatus | Sort-Object Name | ForEach-Object {
        [ordered]@{state=$_.Name;count=$_.Count}
    })
    note='Detailed rows may include residual or unimplemented functionality. Neither ratio proves exhaustive UI enumeration or fresh runtime behavior.'
}
$result | ConvertTo-Json -Depth 8
