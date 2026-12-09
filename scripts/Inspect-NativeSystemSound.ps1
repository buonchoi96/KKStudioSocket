param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [string]$OutputPath
)
$ErrorActionPreference='Stop'
if(!$OutputPath){$OutputPath=Join-Path (Split-Path -Parent $PSScriptRoot) "docs/native-system-sound-callbacks.csv"}
$game=(Resolve-Path -LiteralPath $GamePath).Path
$assemblyPath=Join-Path $game 'CharaStudio_Data/Managed/Assembly-CSharp.dll'
Add-Type -Path (Join-Path $game 'BepInEx/core/Mono.Cecil.dll')
$assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($assemblyPath)
function Walk-Types($type){
    $type
    foreach($nested in $type.NestedTypes){Walk-Types $nested}
}
try {
    $hash=(Get-FileHash -LiteralPath $assemblyPath -Algorithm SHA256).Hash
    $roots=@('Studio.ConfigCtrl','Studio.OptionCtrl','Studio.CameraLightCtrl','Studio.SoundButtonCtrl','Studio.BGMControl','Studio.ENVControl','Studio.OutsideSoundControl','Studio.VoiceControl','Studio.VoiceRegistrationList','Studio.PauseRegistrationList')
    $rows=@(foreach($root in $roots){
        $rootType=$assembly.MainModule.GetType($root)
        if(!$rootType){throw "Missing native root $root"}
        $types=@(Walk-Types $rootType)
        foreach($type in $types){
            foreach($method in $type.Methods | Where-Object {$_.HasBody -and $_.Name -match '^On(ValueChange|EndEdit|Click|Select|Change|Drag)' }){
                $members=@($method.Body.Instructions | Where-Object {$_.OpCode.Name -match '^(call|callvirt|ldfld|stfld|ldsfld|stsfld)$'} | ForEach-Object {$_.Operand.ToString()} | Select-Object -Unique)
                [pscustomobject]@{
                    Root=$root
                    Controller=$type.FullName
                    Callback=$method.Name
                    ParameterTypes=(($method.Parameters | ForEach-Object {$_.ParameterType.FullName}) -join ';')
                    NativeMembers=($members -join ' | ')
                    Status='SOURCE_MAPPED'
                    SourceSHA256=$hash
                }
            }
        }
    })
    $rows | Export-Csv -LiteralPath $OutputPath -NoTypeInformation -Encoding UTF8
    Write-Host ("Mapped {0} named callbacks across {1} root families; assembly SHA256 {2}" -f $rows.Count,$roots.Count,$hash)
} finally {$assembly.Dispose()}
