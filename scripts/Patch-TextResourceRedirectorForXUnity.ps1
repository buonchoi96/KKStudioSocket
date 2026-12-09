param(
    [Parameter(Mandatory=$true)][string]$Source,
    [Parameter(Mandatory=$true)][string]$UnityEngine,
    [Parameter(Mandatory=$true)][string]$Output
)
$ErrorActionPreference = 'Stop'
# The targeted Unity 5.6 runtime has SceneManager. The obsolete XUnity feature probe
# was removed; select the existing modern branch without changing its exception handling.
$cecil = Join-Path $env:USERPROFILE '.nuget\packages\mono.cecil\0.11.6\lib\net40\Mono.Cecil.dll'
if (-not ('Mono.Cecil.AssemblyDefinition' -as [type])) { Add-Type -Path $cecil }
$a = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $Source).Path)
$u = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $UnityEngine).Path)
try {
    if ($a.Name.Name -ne 'KK_TextResourceRedirector' -or $a.Name.Version.ToString() -ne '1.4.4.3' -or $a.Name.HasPublicKey) { throw 'Unsupported source identity.' }
    if ($u.Name.Name -ne 'UnityEngine') { throw 'Unexpected Unity assembly.' }
    $getScene = @($u.MainModule.GetType('UnityEngine.SceneManagement.SceneManager').Methods | Where-Object {$_.FullName -eq 'UnityEngine.SceneManagement.Scene UnityEngine.SceneManagement.SceneManager::GetActiveScene()' -and $_.IsPublic -and $_.IsStatic})
    $getIndex = @($u.MainModule.GetType('UnityEngine.SceneManagement.Scene').Methods | Where-Object {$_.FullName -eq 'System.Int32 UnityEngine.SceneManagement.Scene::get_buildIndex()' -and $_.IsPublic})
    if ($getScene.Count -ne 1 -or $getIndex.Count -ne 1) { throw 'Unity SceneManager API is unavailable.' }
    $method = @($a.MainModule.GetType('IllusionMods.TextResourceRedirector').Methods | Where-Object FullName -eq 'System.Int32 IllusionMods.TextResourceRedirector::GetCurrentTranslationScope()')
    if ($method.Count -ne 1 -or -not $method[0].HasBody) { throw 'Unexpected target method.' }
    $method = $method[0]
    $old = 'System.Boolean XUnity.AutoTranslator.Plugin.Core.Features::get_SupportsSceneManager()'
    $calls = @($method.Body.Instructions | Where-Object {$_.OpCode.Code.ToString() -eq 'Call' -and $_.Operand.FullName -eq $old})
    if ($calls.Count -ne 1 -or @($a.MainModule.GetMemberReferences() | Where-Object FullName -eq $old).Count -ne 1) { throw 'Unexpected probe count.' }
    $call = $calls[0]
    if ($call.Offset -ne 0 -or $call.Next.OpCode.Code.ToString() -ne 'Brtrue_S' -or $call.Next.Operand.Operand.FullName -ne $getScene[0].FullName) { throw 'Unexpected branch shape.' }
    $call.OpCode = [Mono.Cecil.Cil.OpCodes]::Ldc_I4_1
    $call.Operand = $null
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    New-Item -ItemType Directory -Path (Split-Path $out -Parent) -Force | Out-Null
    $a.Write($out)
} finally { $a.Dispose(); $u.Dispose() }
$check = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output))
try {
    $m = $check.MainModule.GetType('IllusionMods.TextResourceRedirector').Methods | Where-Object Name -eq 'GetCurrentTranslationScope'
    if ($m.Body.Instructions[0].OpCode.Code.ToString() -ne 'Ldc_I4_1' -or @($check.MainModule.GetMemberReferences() | Where-Object FullName -eq $old).Count) { throw 'Output verification failed.' }
    $m.Body.Instructions | ForEach-Object ToString
} finally { $check.Dispose() }
