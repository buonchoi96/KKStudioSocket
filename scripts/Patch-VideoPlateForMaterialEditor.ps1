param(
    [Parameter(Mandatory=$true)][string]$VideoPlateSource,
    [Parameter(Mandatory=$true)][string]$MaterialEditorSource,
    [Parameter(Mandatory=$true)][string]$Output
)
$ErrorActionPreference = 'Stop'
# VideoPlate 1.1.1 calls the former three-argument MaterialAPI.SetShader.
# MaterialEditor 4.1 adds an optional preserveRenderQueue=false parameter.
# Source: https://github.com/IllusionMods/KK_Plugins/blob/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/MaterialEditor.Base/MaterialAPI.cs
$cecil = Join-Path $env:USERPROFILE '.nuget\packages\mono.cecil\0.11.6\lib\net40\Mono.Cecil.dll'
if (-not ('Mono.Cecil.AssemblyDefinition' -as [type])) { Add-Type -Path $cecil }
$v = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $VideoPlateSource).Path)
$m = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $MaterialEditorSource).Path)
try {
    if ($v.Name.Name -ne 'KK_VideoPlate' -or $v.Name.Version.ToString() -ne '1.0.0.0' -or $v.Name.HasPublicKey) { throw 'Unexpected VideoPlate assembly identity.' }
    if ($m.Name.Name -ne 'KK_MaterialEditor' -or $m.Name.Version.ToString() -ne '4.1.0.0') { throw 'Unexpected MaterialEditor assembly identity.' }
    $module = $v.MainModule
    $plugin = $module.GetType('VideoPlate.VideoPlate')
    $meta = @($plugin.CustomAttributes | Where-Object {$_.AttributeType.FullName -eq 'BepInEx.BepInPlugin'})
    if ($meta.Count -ne 1 -or $meta[0].ConstructorArguments[0].Value -ne 'org.njaecha.plugins.VideoPlate' -or $meta[0].ConstructorArguments[2].Value -ne '1.1.1') { throw 'Unexpected VideoPlate plugin metadata.' }
    $oldSignature = 'System.Boolean MaterialEditorAPI.MaterialAPI::SetShader(UnityEngine.GameObject,System.String,System.String)'
    $newSignature = 'System.Boolean MaterialEditorAPI.MaterialAPI::SetShader(UnityEngine.GameObject,System.String,System.String,System.Boolean)'
    $newMethod = @($m.MainModule.GetType('MaterialEditorAPI.MaterialAPI').Methods | Where-Object {
        $_.FullName -eq $newSignature -and $_.IsPublic -and $_.IsStatic
    })
    if ($newMethod.Count -ne 1 -or -not $newMethod[0].Parameters[3].IsOptional -or -not $newMethod[0].Parameters[3].HasConstant -or $newMethod[0].Parameters[3].Constant -ne $false) { throw 'Unexpected replacement signature/default.' }
    $method = @($module.GetType('VideoPlate.VideoPlatePlayer').Methods | Where-Object Name -eq 'initAlphaSubsidary')
    if ($method.Count -ne 1 -or -not $method[0].HasBody) { throw 'Target method not uniquely found.' }
    $method = $method[0]
    $calls = @($method.Body.Instructions | Where-Object { $_.OpCode.Code.ToString() -eq 'Call' -and $_.Operand.FullName -eq $oldSignature })
    $refs = @($module.GetMemberReferences() | Where-Object FullName -eq $oldSignature)
    if ($calls.Count -ne 1 -or $refs.Count -ne 1) { throw 'Unexpected old call count.' }
    $call = $calls[0]
    foreach ($i in $method.Body.Instructions) {
        if ($i.Operand -is [Mono.Cecil.Cil.Instruction] -and [object]::ReferenceEquals($i.Operand,$call)) { throw 'Branch targets the call directly.' }
        if ($i.Operand -is [Mono.Cecil.Cil.Instruction[]] -and @($i.Operand | Where-Object { [object]::ReferenceEquals($_,$call) }).Count) { throw 'Switch targets the call directly.' }
    }
    if ($method.Body.HasExceptionHandlers) { throw 'Unexpected exception handlers in target.' }
    $reference = @($module.AssemblyReferences | Where-Object Name -eq 'KK_MaterialEditor')
    if ($reference.Count -ne 1) { throw 'Unexpected MaterialEditor reference count.' }
    $reference[0].Version = $m.Name.Version
    $call.Operand.Parameters.Add((New-Object Mono.Cecil.ParameterDefinition($module.TypeSystem.Boolean)))
    $il = $method.Body.GetILProcessor()
    $il.InsertBefore($call, $il.Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4_0))
    $method.Body.MaxStackSize = $method.Body.MaxStackSize + 1
    $out = [IO.Path]::GetFullPath($Output)
    New-Item -ItemType Directory -Path (Split-Path $out -Parent) -Force | Out-Null
    $v.Write($out)
} finally { $v.Dispose(); $m.Dispose() }
$check = [Mono.Cecil.AssemblyDefinition]::ReadAssembly([IO.Path]::GetFullPath($Output))
try {
    $method = $check.MainModule.GetType('VideoPlate.VideoPlatePlayer').Methods | Where-Object Name -eq 'initAlphaSubsidary'
    $calls = @($method.Body.Instructions | Where-Object {
        $_.OpCode.Code.ToString() -eq 'Call' -and $_.Operand.FullName -eq $newSignature
    })
    if ($calls.Count -ne 1 -or $calls[0].Previous.OpCode.Code.ToString() -ne 'Ldc_I4_0') { throw 'Emitted call verification failed.' }
    if (@($check.MainModule.GetMemberReferences() | Where-Object FullName -eq $oldSignature).Count) { throw 'Old member still referenced.' }
    $calls[0].Previous.ToString()
    $calls[0].ToString()
    Write-Host "Patched VideoPlate: $Output"
} finally { $check.Dispose() }
