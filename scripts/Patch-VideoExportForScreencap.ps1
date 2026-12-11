param(
    [Parameter(Mandatory=$true)][string]$VideoExportSource,
    [Parameter(Mandatory=$true)][string]$ScreencapSource,
    [Parameter(Mandatory=$true)][string]$Output
)
$ErrorActionPreference = 'Stop'
# HSPlugins r2.26 reads Resolution360.Value as an integer in get_currentSize.
# BepisPlugins r21.2 uses Resolution360Size (Int32 enum with pixel-valued constants).
# Sources: https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/VideoExport.Core/ScreenshotPlugins/ScreencapPlugin.cs
# https://github.com/IllusionMods/BepisPlugins/blob/0be3f196fd5ad9fa1e50ed2ae0485bcc8948a58a/src/Core_Screencap/ScreenshotManager.cs
$root = Split-Path $PSScriptRoot -Parent
$stage = [IO.Path]::GetFullPath((Join-Path $root 'bin\updates')).TrimEnd('\')+'\'
$out = [IO.Path]::GetFullPath($(if ([IO.Path]::IsPathRooted($Output)) { $Output } else { Join-Path (Get-Location).Path $Output }))
if (!$out.StartsWith($stage,[StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $out)) { throw 'Output must be a new staged file.' }
$inputPath = (Resolve-Path -LiteralPath $VideoExportSource).Path
$providerPath = (Resolve-Path -LiteralPath $ScreencapSource).Path
if ((Get-FileHash -LiteralPath $inputPath).Hash -ne '31E7DBCE4FC87A280AD1016586786E886F4D357E174E7D6954544E8B70677BC9' -or
    (Get-FileHash -LiteralPath $providerPath).Hash -ne 'FEB403EC5E720C11619836DA6F5F98D6994CD5CEBC8277E495F1500E6A310A2F') { throw 'Unreviewed input assembly hash.' }
$cecil = Join-Path $env:USERPROFILE '.nuget\packages\mono.cecil\0.11.6\lib\net40\Mono.Cecil.dll'
if (-not ('Mono.Cecil.AssemblyDefinition' -as [type])) { Add-Type -Path $cecil }
$oldGetter = 'BepInEx.Configuration.ConfigEntry`1<System.Int32> Screencap.ScreenshotManager::get_Resolution360()'
$newGetter = 'BepInEx.Configuration.ConfigEntry`1<Screencap.Resolution360Size> Screencap.ScreenshotManager::get_Resolution360()'
$oldValue = '!0 BepInEx.Configuration.ConfigEntry`1<System.Int32>::get_Value()'
$newValue = '!0 BepInEx.Configuration.ConfigEntry`1<Screencap.Resolution360Size>::get_Value()'
$typeName = 'VideoExport.ScreenshotPlugins.ScreencapPlugin'
$v = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($inputPath)
$s = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($providerPath)
try {
    if ($v.Name.Name -ne 'VideoExport' -or $v.Name.Version.ToString() -ne '2.1.1.0' -or $v.Name.HasPublicKey -or
        $s.Name.Name -ne 'Screencap' -or $s.Name.Version.ToString() -ne '21.2.0.0') { throw 'Unexpected assembly identity.' }
    $enum = $s.MainModule.GetType('Screencap.Resolution360Size')
    if (!$enum.IsEnum -or $enum.Fields[0].Name -ne 'value__' -or $enum.Fields[0].FieldType.FullName -ne 'System.Int32' -or
        (@($enum.Fields | Where-Object HasConstant | ForEach-Object { [int]$_.Constant } | Sort-Object) -join ',') -ne '1024,2048,4096,8192') { throw 'Unexpected enum storage or values.' }
    $getter = @($s.MainModule.GetType('Screencap.ScreenshotManager').Methods | Where-Object { $_.FullName -eq $newGetter -and $_.IsPublic -and $_.IsStatic })
    if ($getter.Count -ne 1) { throw 'Unexpected replacement getter.' }
    $module = $v.MainModule
    $method = @($module.GetType($typeName).Methods | Where-Object { $_.Name -eq 'get_currentSize' -and $_.HasBody })
    if ($method.Count -ne 1 -or $method[0].Body.HasExceptionHandlers) { throw 'Unexpected target method.' }
    $method = $method[0]
    $calls = @($method.Body.Instructions | Where-Object { $_.OpCode.Code.ToString() -eq 'Call' -and $_.Operand.FullName -eq $oldGetter })
    $refs = @($module.GetMemberReferences() | Where-Object FullName -eq $oldGetter)
    if ($calls.Count -ne 3 -or $refs.Count -ne 1) { throw 'Unexpected original getter references.' }
    foreach ($call in $calls) {
        if ($call.Next.OpCode.Code.ToString() -ne 'Callvirt' -or $call.Next.Operand.FullName -ne $oldValue -or
            !$call.Next.Operand.HasThis -or $call.Next.Next.OpCode.Code.ToString() -ne 'Conv_R4') { throw 'Unexpected getter/value/conversion sequence.' }
    }
    $scope = @($module.AssemblyReferences | Where-Object Name -eq 'Screencap')
    if ($scope.Count -ne 1 -or $scope[0].Version.ToString() -ne '1.0.0.0') { throw 'Unexpected old provider scope.' }
    $scope[0].Version = $s.Name.Version
    $imported = $module.ImportReference($getter[0])
    if ($imported.FullName -ne $newGetter) { throw 'Imported getter signature differs.' }
    foreach ($call in $calls) {
        $originalValue = $call.Next.Operand
        $value = [Mono.Cecil.MethodReference]::new('get_Value',$originalValue.ReturnType,$imported.ReturnType)
        $value.HasThis = $originalValue.HasThis
        $value.ExplicitThis = $originalValue.ExplicitThis
        $value.CallingConvention = $originalValue.CallingConvention
        if ($value.FullName -ne $newValue) { throw 'Constructed value getter signature differs.' }
        $call.Operand = $imported
        $call.Next.Operand = $value
    }
    New-Item -ItemType Directory -Path (Split-Path $out -Parent) -Force | Out-Null
    $v.Write($out)
} finally { $v.Dispose(); $s.Dispose() }
$check = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($out)
try {
    $method = $check.MainModule.GetType($typeName).Methods | Where-Object Name -eq 'get_currentSize'
    $calls = @($method.Body.Instructions | Where-Object { $_.OpCode.Code.ToString() -eq 'Call' -and $_.Operand.FullName -eq $newGetter })
    if ($calls.Count -ne 3 -or @($check.MainModule.GetMemberReferences() | Where-Object FullName -eq $oldGetter).Count) { throw 'Emitted getter verification failed.' }
    foreach ($call in $calls) {
        if ($call.Next.OpCode.Code.ToString() -ne 'Callvirt' -or $call.Next.Operand.FullName -ne $newValue -or $call.Next.Next.OpCode.Code.ToString() -ne 'Conv_R4') { throw 'Emitted value getter verification failed.' }
        $call.ToString(); $call.Next.ToString(); $call.Next.Next.ToString()
    }
    $refs = @($check.MainModule.AssemblyReferences | Where-Object Name -eq 'Screencap')
    if ($refs.Count -ne 1 -or $refs[0].Version.ToString() -ne '21.2.0.0') { throw 'Emitted provider scope differs.' }
    Write-Host ('Staged compatibility patch SHA256: ' + (Get-FileHash -LiteralPath $out).Hash)
} finally { $check.Dispose() }