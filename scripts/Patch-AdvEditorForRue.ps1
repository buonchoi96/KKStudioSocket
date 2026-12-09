param(
    [Parameter(Mandatory=$true)][string]$AdvSource,
    [Parameter(Mandatory=$true)][string]$RueSource,
    [Parameter(Mandatory=$true)][string]$Output
)
$ErrorActionPreference = 'Stop'
# This narrowly scoped patch ports ADV_Editor 1.2 SendToInspector to the RUE 6 API.
# Source: https://github.com/ManlyMarco/ADV_Editor/blob/f16ea6dc0677f79947a1e7e591bdb20b007bfe33/src/Core_ADVeditor/AdvEditor.cs
# Old: editorCore.Inspector.Push(...)
# New: Inspector.Instance.Push(...)
$cecil = Join-Path $env:USERPROFILE '.nuget\packages\mono.cecil\0.11.6\lib\net40\Mono.Cecil.dll'
if (-not ('Mono.Cecil.AssemblyDefinition' -as [type])) { Add-Type -Path $cecil }
$adv = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $AdvSource).Path)
$rue = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $RueSource).Path)
try {
    if ($adv.Name.Name -ne 'KK_ADVeditor' -or $adv.Name.Version.ToString() -ne '1.2.0.0' -or $adv.Name.HasPublicKey) { throw 'Unsupported ADV source identity.' }
    if ($rue.Name.Name -ne 'RuntimeUnityEditor.Core' -or $rue.Name.Version.ToString() -ne '6.3.2.2') { throw 'Unsupported RUE target identity.' }
    $module = $adv.MainModule
    $method = @($module.GetType('KK_ADVeditor.AdvEditor').Methods | Where-Object Name -eq 'SendToInspector')
    if ($method.Count -ne 1 -or -not $method[0].HasBody) { throw 'SendToInspector method not uniquely located.' }
    $method = $method[0]
    $oldCalls = @($method.Body.Instructions | Where-Object {
        $_.OpCode.Code.ToString() -eq 'Callvirt' -and
        $_.Operand.FullName -eq 'RuntimeUnityEditor.Core.Inspector.Inspector RuntimeUnityEditor.Core.RuntimeUnityEditorCore::get_Inspector()'
    })
    if ($oldCalls.Count -ne 1 -or $oldCalls[0].Previous.OpCode.Code.ToString() -ne 'Ldloc_0') { throw 'Unexpected old getter IL pattern.' }
    $call = $oldCalls[0]
    $featureDef = $rue.MainModule.GetType('RuntimeUnityEditor.Core.FeatureBase'+[char]96+'1')
    $getter = @($featureDef.Methods | Where-Object { $_.Name -eq 'get_Instance' -and $_.IsPublic -and $_.IsStatic -and $_.Parameters.Count -eq 0 })
    if ($getter.Count -ne 1 -or -not $getter[0].ReturnType.IsGenericParameter -or $getter[0].ReturnType.Position -ne 0) { throw 'RUE generic singleton getter mismatch.' }
    $inspectorDef = $rue.MainModule.GetType('RuntimeUnityEditor.Core.Inspector.Inspector')
    if ($inspectorDef.BaseType.FullName -ne 'RuntimeUnityEditor.Core.Window'+[char]96+'1<RuntimeUnityEditor.Core.Inspector.Inspector>') { throw 'RUE Inspector inheritance mismatch.' }
    $windowDef = $rue.MainModule.GetType('RuntimeUnityEditor.Core.Window'+[char]96+'1')
    if ($windowDef.BaseType.GetElementType().FullName -ne $featureDef.FullName) { throw 'RUE Window inheritance mismatch.' }
    $reference = @($module.AssemblyReferences | Where-Object Name -eq 'RuntimeUnityEditor.Core')
    if ($reference.Count -ne 1) { throw 'Unexpected RUE reference count.' }
    # Preserve the old TypeReference scope object, updating only its version.
    $reference[0].Version = $rue.Name.Version
    $inspectorType = $call.Operand.ReturnType
    $featureType = New-Object Mono.Cecil.TypeReference('RuntimeUnityEditor.Core', ('FeatureBase'+[char]96+'1'), $module, $reference[0])
    $typeParameter = New-Object Mono.Cecil.GenericParameter('T', $featureType)
    $featureType.GenericParameters.Add($typeParameter)
    $instanceType = New-Object Mono.Cecil.GenericInstanceType($featureType)
    $instanceType.GenericArguments.Add($inspectorType)
    $replacement = New-Object Mono.Cecil.MethodReference('get_Instance', $typeParameter, $instanceType)
    $replacement.HasThis = $false
    # Remove the instance receiver and replace it with the static generic getter.
    $call.Previous.OpCode = [Mono.Cecil.Cil.OpCodes]::Nop
    $call.Previous.Operand = $null
    $call.OpCode = [Mono.Cecil.Cil.OpCodes]::Call
    $call.Operand = $replacement
    $outDir = Split-Path ([IO.Path]::GetFullPath($Output)) -Parent
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
    $adv.Write([IO.Path]::GetFullPath($Output))
} finally {
    $adv.Dispose()
    $rue.Dispose()
}
$check = [Mono.Cecil.AssemblyDefinition]::ReadAssembly([IO.Path]::GetFullPath($Output))
try {
    $method = $check.MainModule.GetType('KK_ADVeditor.AdvEditor').Methods | Where-Object Name -eq 'SendToInspector'
    $newCalls = @($method.Body.Instructions | Where-Object {
        $_.OpCode.Code.ToString() -eq 'Call' -and $_.Operand.Name -eq 'get_Instance' -and $_.Operand.DeclaringType.FullName -like 'RuntimeUnityEditor.Core.FeatureBase*<RuntimeUnityEditor.Core.Inspector.Inspector>'
    })
    if ($newCalls.Count -ne 1) { throw 'Rewritten call not found in emitted assembly.' }
    if (@($check.MainModule.GetMemberReferences() | Where-Object Name -eq 'get_Inspector').Count -ne 0) { throw 'Old getter still referenced.' }
    $method.Body.Instructions | ForEach-Object ToString
    Write-Host "Patched ADV: $Output"
} finally { $check.Dispose() }
