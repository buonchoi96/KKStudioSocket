param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [string]$OutputPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'docs/native-ui-field-inventory.csv'),
    [string]$FamilyOutputPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'docs/native-ui-type-families.csv')
)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GamePath).Path
$assemblyPath=Join-Path $game 'CharaStudio_Data/Managed/Assembly-CSharp.dll'
Add-Type -Path (Join-Path $game 'BepInEx/core/Mono.Cecil.dll')
function Get-NestedTypes($types) {
    foreach($type in $types){
        $type
        if($type.HasNestedTypes){Get-NestedTypes $type.NestedTypes}
    }
}
$controlPattern='^(UnityEngine\.UI\.(Button|Toggle|ToggleGroup|Slider|InputField|Dropdown|Scrollbar|ScrollRect|Selectable)|TMPro\.(TMP_InputField|TMP_Dropdown)|Studio\.(VoiceNode|StudioNode|ThumbnailNode))$'
function Get-ControlType($type) {
    if($type.FullName -match $controlPattern){return $type.FullName}
    if($type -is [Mono.Cecil.ArrayType]){return Get-ControlType $type.ElementType}
    if($type -is [Mono.Cecil.GenericInstanceType] -and $type.ElementType.FullName -eq 'System.Collections.Generic.List`1'){
        return Get-ControlType $type.GenericArguments[0]
    }
    return $null
}
$assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($assemblyPath)
try {
    $hash=(Get-FileHash -LiteralPath $assemblyPath -Algorithm SHA256).Hash
    $rows=@(foreach($type in (Get-NestedTypes $assembly.MainModule.Types)){
        if($type.FullName -notlike 'Studio.*'){continue}
        foreach($field in $type.Fields){
            if($field.IsStatic){continue}
            $kind=Get-ControlType $field.FieldType
            if($kind){
                [pscustomobject]@{
                    DeclaringType=$type.FullName
                    Field=$field.Name
                    FieldType=$field.FieldType.FullName
                    ControlType=$kind
                    SourceSHA256=$hash
                    Evidence='STATIC_ABI_ONLY'
                    RuntimeInstances='UNVERIFIED'
                }
            }
        }
    })
    $rows | Sort-Object DeclaringType,Field | Export-Csv -LiteralPath $OutputPath -NoTypeInformation -Encoding UTF8
    $rows | Group-Object {$_.DeclaringType.Split('/')[0]} | Sort-Object Name | ForEach-Object {
        [pscustomobject]@{RootType=$_.Name;StaticFieldCount=$_.Count;Status='REQUIRES_RUNTIME_MAPPING'}
    } | Export-Csv -LiteralPath $FamilyOutputPath -NoTypeInformation -Encoding UTF8
    Write-Host ("Inventory: {0} fields, {1} declaring types; assembly SHA256 {2}" -f $rows.Count,(@($rows | Group-Object DeclaringType)).Count,$hash)
} finally {$assembly.Dispose()}
