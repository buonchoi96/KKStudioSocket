param(
    [Parameter(Mandatory=$true)][string]$PluginSource,
    [Parameter(Mandatory=$true)][string]$JsonSource,
    [Parameter(Mandatory=$true)][string]$OutputDirectory
)
$ErrorActionPreference='Stop'
$cecil=Join-Path $env:USERPROFILE '.nuget\packages\mono.cecil\0.11.6\lib\net40\Mono.Cecil.dll'
if(-not ('Mono.Cecil.AssemblyDefinition' -as [type])){Add-Type -Path $cecil}
$plugin=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $PluginSource).Path)
$json=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $JsonSource).Path)
$out=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
try{
    if($plugin.Name.Name -ne 'AnimationLoader.Koikatu' -or $plugin.Name.Version.ToString() -ne '1.1.3.4' -or $plugin.Name.HasPublicKey){throw 'Unexpected plugin identity.'}
    if($json.Name.Name -ne 'Newtonsoft.Json' -or $json.Name.Version.ToString() -ne '13.0.0.0' -or $json.MainModule.RuntimeVersion -ne 'v2.0.50727'){throw 'Expected Newtonsoft.Json 13 for CLR 2.0/.NET 3.5.'}
    $refs=@($plugin.MainModule.AssemblyReferences|Where-Object Name -eq 'Newtonsoft.Json')
    if($refs.Count -ne 1 -or $refs[0].FullName -ne $json.Name.FullName){throw 'JSON dependency identity mismatch.'}
    $used=@($plugin.MainModule.GetMemberReferences()|Where-Object {$_.DeclaringType.Scope.Name -eq 'Newtonsoft.Json'}|ForEach-Object FullName|Sort-Object)
    $expected=@('System.Object Newtonsoft.Json.JsonSerializer::Deserialize(System.IO.TextReader,System.Type)','System.Void Newtonsoft.Json.JsonSerializer::.ctor()')|Sort-Object
    if(@(Compare-Object $expected $used).Count){throw 'Unexpected JSON API use.'}
    $json.Name.Name='KKAnimationLoader.Json'
    $json.Name.PublicKey=[byte[]]@()
    $json.Name.PublicKeyToken=[byte[]]@()
    $json.Name.HasPublicKey=$false
    $json.MainModule.Name='KKAnimationLoader.Json.dll'
    $json.MainModule.Attributes=[Mono.Cecil.ModuleAttributes]([int]$json.MainModule.Attributes -band (-bnot [int][Mono.Cecil.ModuleAttributes]::StrongNameSigned))
    $refs[0].Name='KKAnimationLoader.Json'
    $refs[0].PublicKey=[byte[]]@()
    $refs[0].PublicKeyToken=[byte[]]@()
    $refs[0].HasPublicKey=$false
    New-Item -ItemType Directory -Path $out -Force|Out-Null
    $json.Write((Join-Path $out 'KKAnimationLoader.Json.dll'))
    $plugin.Write((Join-Path $out 'AnimationLoader.Koikatu.dll'))
}finally{$plugin.Dispose();$json.Dispose()}
$p=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $out 'AnimationLoader.Koikatu.dll'))
$j=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $out 'KKAnimationLoader.Json.dll'))
try{
    $r=@($p.MainModule.AssemblyReferences|Where-Object Name -eq 'KKAnimationLoader.Json')
    if($r.Count -ne 1 -or $r[0].FullName -ne $j.Name.FullName -or $j.Name.HasPublicKey -or @($p.MainModule.AssemblyReferences|Where-Object Name -eq 'Newtonsoft.Json').Count){throw 'Isolated identity verification failed.'}
    Write-Host "Isolated assembly: $($j.Name.FullName)"
}finally{$p.Dispose();$j.Dispose()}
