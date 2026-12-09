param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [string]$OutputPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'docs/native-system-effect-callbacks.csv')
)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GamePath).Path
$assemblyPath=Join-Path $game 'CharaStudio_Data/Managed/Assembly-CSharp.dll'
Add-Type -Path (Join-Path $game 'BepInEx/core/Mono.Cecil.dll')
$assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($assemblyPath)
try {
    $hash=(Get-FileHash -LiteralPath $assemblyPath -Algorithm SHA256).Hash
    $type=$assembly.MainModule.GetType('Studio.SystemButtonCtrl')
    if(!$type){throw 'Studio.SystemButtonCtrl not found'}
    $rows=@(foreach($nested in $type.NestedTypes){
        foreach($method in $nested.Methods | Where-Object {$_.HasBody -and $_.Name -match '^On(ValueChanged|EndEdit|Click)'}){
            $members=@($method.Body.Instructions |
                Where-Object {$_.OpCode.Name -match '^(call|callvirt|ldfld|stfld|ldsfld|stsfld)$'} |
                ForEach-Object {$_.Operand.ToString()} | Select-Object -Unique)
            [pscustomobject]@{
                Controller=$nested.Name
                Callback=$method.Name
                ParameterTypes=(($method.Parameters | ForEach-Object {$_.ParameterType.FullName}) -join ';')
                NativeMembers=($members -join ' | ')
                Status='SOURCE_MAPPED'
                SourceSHA256=$hash
            }
        }
    })
    $rows | Export-Csv -LiteralPath $OutputPath -NoTypeInformation -Encoding UTF8
    Write-Host ("Mapped {0} callback signatures; assembly SHA256 {1}" -f $rows.Count,$hash)
} finally {$assembly.Dispose()}
