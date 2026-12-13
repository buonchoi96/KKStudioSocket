param(
    [Parameter(Mandatory=$true)][string]$GamePath,
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$EvidencePrefix = 'ui-regression',
    [switch]$FocusGeBo,
    [switch]$VerifyNavigationRestart,
    [switch]$VerifyQuickAccessRestart,
    [switch]$FocusSceneSettings,
    [switch]$FocusAddonLite,
    [switch]$FocusTimeline,
    [switch]$FocusRenderer,
    [switch]$FocusLifetime,
    [switch]$FocusProjectorCatalog,
    [switch]$ShowStartupDialog,
    [switch]$FocusNodes,
    [switch]$FocusQuickAccess,
    [switch]$FocusPostMaterial,
    [switch]$FocusConfig,
    [switch]$FocusNative,
    [switch]$FocusNativeTimestampSave,
    [switch]$FocusNativeMapMob,
    [switch]$FocusNativeMapPanel,
    [switch]$FocusNativeStartupLoad,
    [switch]$FocusNativeIntegration,
    [switch]$FocusNativeToolbar,
    [switch]$FocusNativeSystem,
    [switch]$FocusNativeSound,
    [switch]$FocusNativeOptionLight,
    [switch]$FocusNativeOptionNested,
    [switch]$FocusNativeRouteEdit,
    [switch]$FocusNativeAdd,
    [switch]$FocusNativeItemVanilla,
    [switch]$FocusNativeMedia,
    [switch]$FocusNativeCharacter,
    [switch]$FocusNativeCharacterStatus,
    [switch]$FocusNativeRegistration,
    [switch]$VerifyNativePoseDat,
    [switch]$FocusMaterialCharacter,
    [switch]$FocusNativeExit,
    [ValidateRange(90,300)][int]$TestTimeoutSeconds=90,
    [ValidateRange(30,360)][int]$StartupTimeoutSeconds=180,
    [ValidateRange(1,86400)][int]$QueueWaitSeconds=900
)
$ErrorActionPreference='Stop'
if($VerifyNativePoseDat -and -not $FocusNativeRegistration){throw 'VerifyNativePoseDat requires FocusNativeRegistration'}
if($VerifyNavigationRestart -and -not $FocusGeBo){throw 'Restart diagnostic requires FocusGeBo'}
if($VerifyQuickAccessRestart -and (!$FocusQuickAccess -or $VerifyNavigationRestart)){throw 'QuickAccessBox restart requires FocusQuickAccess only'}
if($FocusPostMaterial -and ($FocusGeBo -or $FocusSceneSettings -or $FocusAddonLite -or $FocusTimeline -or $FocusRenderer -or $FocusLifetime -or $FocusProjectorCatalog -or $FocusNodes -or $FocusQuickAccess -or $FocusConfig)){throw 'FocusPostMaterial is a standalone suffix diagnostic'}
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$root=(Get-Location).Path
$game=(Resolve-Path -LiteralPath $GamePath).Path
if($env:KKSTUDIOSOCKET_VERIFY_STOCK_PRIMITIVES -ceq '1'){$env:KKSTUDIOSOCKET_PRIMITIVE_GAME_PATH=$game}
if($env:KKSTUDIOSOCKET_VERIFY_STOCK_MAPS -ceq '1'){$env:KKSTUDIOSOCKET_STOCK_MAP_GAME_PATH=$game}
if($env:KKSTUDIOSOCKET_VERIFY_ORDINARY_ITEMS -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_SCENE_FURNITURE -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_SCENE_BASE -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_SCENE_COMPLEX_SHELF -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_ITEM_LAYER_HETEROGENEOUS -ceq '1'){$env:KKSTUDIOSOCKET_ORDINARY_ITEM_GAME_PATH=$game}
# Derive the FK fixture root from the authoritative runner game path, not the caller environment.
if($env:KKSTUDIOSOCKET_VERIFY_FK_ITEM -ceq '1'){
    if(!(Test-Path -LiteralPath (Join-Path $game 'CharaStudio.exe'))){throw 'FK fixture game path is not a Studio installation'}
    $env:KKSTUDIOSOCKET_FK_ITEM_GAME_PATH=$game
}
$nodesVertical=$env:KKSTUDIOSOCKET_VERIFY_NODES_VERTICAL -ceq '1'
if($nodesVertical -and (!$FocusNodes -or $env:KKSTUDIOSOCKET_VERIFY_NODES_GEOMETRY -cne '1' -or $ShowStartupDialog -or $VerifyNavigationRestart -or $VerifyQuickAccessRestart)){throw 'Vertical geometry fixture requires non-restarting FocusNodes with geometry opt-in'}
. (Join-Path $PSScriptRoot 'StudioRuntimeQueue.ps1')
if($env:KKSTUDIOSOCKET_VERIFY_MATERIAL_LISTS -ceq '1'){if(!$FocusNativeAdd){throw 'Material lists require FocusNativeAdd'};$env:KKSTUDIOSOCKET_MATERIAL_LIST_GAME_PATH=$game}
$queueDirectory=Join-Path $root 'docs\agent-reports\runtime-queue'
$queueOwner=Enter-StudioRuntimeQueue $queueDirectory $EvidencePrefix $QueueWaitSeconds
Write-Host "Studio FIFO acquired: $EvidencePrefix (PID $PID)"
$queueReleased=$false
$script:knownTestFailure=$null
$script:runnerTestIds=@()
$script:runnerStudioIds=@()
try {
# Windows may retain a terminated process entry while another handle is held.
# Ignore only a kernel-confirmed exited entry with no open handles; uncertainty
# or a live process remains a hard block for deployment/restoration.
function Get-LiveGameProcesses {
    foreach($candidate in @(Get-Process CharaStudio,Koikatu,'Koikatsu Party' -ErrorAction SilentlyContinue)){
        $dead=$false
        try{$dead=$candidate.HasExited -and $candidate.HandleCount -eq 0}catch{}
        if($dead){$candidate.Dispose()}else{$candidate}
    }
}
if(Get-LiveGameProcesses){throw 'Close game processes before the disposable regression'}
if(Get-NetTCPConnection -LocalPort 8765 -State Listen -ErrorAction SilentlyContinue){throw 'WebSocket port already in use'}
if(-not (Test-Path -LiteralPath (Join-Path $game 'CharaStudio.exe'))){throw 'CharaStudio.exe not found'}
powershell.exe -NoProfile -ExecutionPolicy Bypass -File build.ps1 deploy Release kk -GamePath $game
if($LASTEXITCODE -ne 0){throw 'Build/deploy failed'}
$backup=Join-Path $root ('bin\ui-regression-pretest-'+(Get-Date -Format yyyyMMdd-HHmmssfff))
New-Item -ItemType Directory -Path $backup -Force|Out-Null
$paths=@('BepInEx\cache\KK_QuickAccessBox.cache','BepInEx\cache\KK_QuickAccessBox.recents','BepInEx\cache\KK_QuickAccessBox.faves','BepInEx\cache\KK_QuickAccessBox.blacklist','BepInEx\config\KK_QuickAccessBox.cfg','BepInEx\config\com.joan6694.illusionplugins.nodesconstraints.cfg','BepInEx\config\com.joan6694.illusionplugins.timeline.cfg','BepInEx\config\com.deathweasel.bepinex.materialeditor.cfg','BepInEx\config\com.gebo.BepInEx.StudioSceneInitialCamera.cfg','BepInEx\config\com.gebo.BepInEx.StudioSceneNavigation.cfg','UserData\config\system.xml','UserData\config\voice.xml','UserData\studio\option.xml','UserData\studio\work.dat','BepInEx\config\com.bepis.bepinex.configurationmanager.cfg','BepInEx\config\MarC0.FPSCounter.cfg','BepInEx\config\RendererEditor.cfg','BepInEx\config\keelhauled.studioaddonlite.cfg','BepInEx\config\com.deathweasel.bepinex.studiocustommasking.cfg','BepInEx\cache\StudioSceneNavigation.LastLoadedScene.data','BepInEx\config\com.gebo.BepInEx.StudioSceneNavigation.LastLoadedScene.data','UserData\studio\StudioSceneNavigation.LastLoadedScene.data','BepInEx\config\marco.FolderBrowser.cfg','BepInEx\config\com.bepis.bepinex.screenshotmanager.cfg')
$windowResize=$env:KKSTUDIOSOCKET_VERIFY_WINDOW_RESIZE -ceq '1'
if($windowResize){
    if(!$FocusNativeAdd -or $ShowStartupDialog -or $VerifyNavigationRestart -or $VerifyQuickAccessRestart){throw 'Window resize requires standalone FocusNativeAdd'}
    $paths+='BepInEx\config\StudioWindowResize.cfg'
}
if($env:KKSTUDIOSOCKET_VERIFY_CAMERA_TWEAKS -ceq '1'){
    if(!$FocusNativeAdd){throw 'Camera tweaks requires FocusNativeAdd'}
    $paths+='BepInEx\config\StudioCameraTweaks.cfg'
}
if($env:KKSTUDIOSOCKET_VERIFY_COPY_SELECTION -ceq '1'){
    if(!$FocusNativeToolbar){throw 'Copy selection requires FocusNativeToolbar'}
    $paths+='BepInEx\config\org.njaecha.plugins.selectnewobjectoncopy.cfg'
}
if($env:KKSTUDIOSOCKET_VERIFY_ITEM_LAYER_SHORTCUT -ceq '1'){
    if(!$FocusConfig){throw 'Item Layer Edit shortcut requires FocusConfig'}
    $paths+='BepInEx\config\keelhauled.itemlayeredit.cfg'
}
if($env:KKSTUDIOSOCKET_VERIFY_CONFIG_DOUBLE -ceq '1'){
    if(!$FocusConfig){throw 'Double fixture requires FocusConfig'}
    $doubleCfg=Join-Path $game 'BepInEx\config\KKStudioSocket.cfg'
    if((Test-Path -LiteralPath $doubleCfg) -and (Select-String -LiteralPath $doubleCfg -Pattern '^\[KKSS E2E Double Fixture\]' -Quiet)){throw 'Preexisting Double fixture config; refuse to overwrite'}
    $paths+='BepInEx\config\KKStudioSocket.cfg'
}
if($env:KKSTUDIOSOCKET_VERIFY_RUE_VISIBILITY -ceq '1'){
    if(!$FocusConfig){throw 'Runtime Unity Editor visibility requires FocusConfig'}
    $paths+='BepInEx\config\RuntimeUnityEditor.cfg'
}
# Coupled release qualification must preserve both participating plugin configs and loader caches.
if($env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR){
    if($env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -notin @('baseline','r21.2-compatible')){throw 'Invalid reviewed Bepis pair'}
    $paths+=@(
        'BepInEx\config\com.bepis.bgmloader.cfg',
        'BepInEx\config\com.bepis.bepinex.colorcorrector.cfg',
        'BepInEx\config\KK_com.bepis.bepinex.configurationmanager.cfg',
        'BepInEx\config\com.bepis.bepinex.extendedsave.cfg',
        'BepInEx\config\com.bepis.bepinex.inputunlocker.cfg',
        'BepInEx\config\com.bepis.bepinex.sideloader.cfg',
        'BepInEx\config\com.bepis.bepinex.sliderunlocker.cfg',
        'BepInEx\config\com.joan6694.illusionplugins.videoexport.cfg',
        'BepInEx\cache\chainloader_typeloader.dat',
        'BepInEx\cache\harmony_interop_cache.dat',
        'BepInEx\cache\sideloader_zipmod_cache.bin.0',
        'BepInEx\cache\sideloader_zipmod_cache.bin.ver'
    )
    foreach($rel in $paths){
        $target=Join-Path $game $rel
        if(Test-Path -LiteralPath $target){
            $f=Get-Item -LiteralPath $target -Force
            if($f.PSIsContainer -or ($f.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Invalid preference/cache target: $rel"}
        }
    }
}
# Preserve BetterSceneLoader config even in ordinary regressions when the plugin is installed.
$betterSceneDll=Join-Path $game 'BepInEx\plugins\BetterSceneLoader.Koikatu.dll'
if(Test-Path -LiteralPath $betterSceneDll){
    $paths+=@('BepInEx\config\keelhauled.bettersceneloader.cfg')
}
$kkusConfigRel='BepInEx\config\com.joan6694.illusionplugins.kkus.cfg'
if($FocusNativeItemVanilla){
    $configItem=Get-Item -LiteralPath (Join-Path $game $kkusConfigRel)
    if($configItem.PSIsContainer -or ($configItem.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Invalid KKUS configuration file'}
    $dll=Join-Path $game 'BepInEx\plugins\KKUS.dll'
    if((Get-FileHash -LiteralPath $dll).Hash -cne '11CA8B4AB8F543BE93CAF4BB82072C9495DA0BD13A27DF0D3B21503EF3549591'){throw 'Unreviewed KKUS module'}
    $paths+=@($kkusConfigRel)
}
$poseConfigRel='BepInEx\config\com.deathweasel.bepinex.posefolders.cfg'
if($VerifyNativePoseDat){
    if(-not (Test-Path -LiteralPath (Join-Path $game $poseConfigRel) -PathType Leaf)){throw 'PoseTools config missing'}
    $paths+=@($poseConfigRel)
}
$rows=@(foreach($rel in $paths){
    $target=Join-Path $game $rel
    $present=Test-Path -LiteralPath $target
    $saved=Join-Path $backup ([IO.Path]::GetFileName($rel))
    $hash=''
    if($present){Copy-Item -LiteralPath $target -Destination $saved;$hash=(Get-FileHash -LiteralPath $saved).Hash}
    [pscustomobject]@{Path=$target;Present=$present;Backup=$saved;SHA256=$hash}
})
$rows|Export-Csv (Join-Path $backup 'manifest.csv') -NoTypeInformation -Encoding UTF8
$python=(Get-Command python -ErrorAction Stop).Source
$evidence=Join-Path $root 'docs\evidence'
New-Item -ItemType Directory -Path $evidence -Force|Out-Null
# Unity occasionally shows its native graphics configuration dialog before startup.
# Accept the existing configuration only for the exact runner-owned Studio process.
function Confirm-StudioLaunchDialog([Diagnostics.Process]$studioProcess) {
    $studioProcess.Refresh()
    if($studioProcess.HasExited -or $studioProcess.MainWindowTitle -cne 'CharaStudio Configuration' -or $studioProcess.MainWindowHandle -eq [IntPtr]::Zero){return $false}
    Add-Type -AssemblyName UIAutomationClient
    Add-Type -AssemblyName UIAutomationTypes
    if(-not ('KKStudioSocket.RunnerNative' -as [type])){
        Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
namespace KKStudioSocket {
    public static class RunnerNative {
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint timeout, out UIntPtr result);
    }
}
"@
    }
    $root=[Windows.Automation.AutomationElement]::FromHandle($studioProcess.MainWindowHandle)
    if($null -eq $root -or $root.Current.ProcessId -ne $studioProcess.Id){return $false}
    $condition=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty,'Play!')
    $buttons=$root.FindAll([Windows.Automation.TreeScope]::Descendants,$condition)
    if($buttons.Count -ne 1){return $false}
    $button=$buttons[0]
    $h=[IntPtr]$button.Current.NativeWindowHandle
    [uint32]$owner=0
    if($h -eq [IntPtr]::Zero -or -not $button.Current.IsEnabled -or -not [KKStudioSocket.RunnerNative]::IsWindow($h)){return $false}
    [void][KKStudioSocket.RunnerNative]::GetWindowThreadProcessId($h,[ref]$owner)
    if($owner -ne $studioProcess.Id){return $false}
    [UIntPtr]$result=[UIntPtr]::Zero
    # BM_CLICK, SMTO_ABORTIFHUNG, two-second bound. No physical input or setting changes.
    if([KKStudioSocket.RunnerNative]::SendMessageTimeout($h,0x00F5,[IntPtr]::Zero,[IntPtr]::Zero,2,2000,[ref]$result) -eq [IntPtr]::Zero){
        throw 'Native Studio startup confirmation timed out'
    }
    Write-Host "Accepted existing Unity startup configuration for runner-owned PID $owner"
    return $true
}
# Close only the Process object returned by Start-Process. Releasing its handle
# and allowing a bounded reaping interval avoids a false concurrent-game alarm.
function Close-OwnedStudio([Diagnostics.Process]$studioProcess) {
    $ownedId=$null
    if($null -ne $studioProcess){
        $ownedId=$studioProcess.Id
        if(-not $studioProcess.HasExited){
            if(-not $studioProcess.CloseMainWindow() -or -not $studioProcess.WaitForExit(5000)){
                if(-not $studioProcess.HasExited){Stop-Process -InputObject $studioProcess -Force}
                if(-not $studioProcess.WaitForExit(20000)){
                    $studioProcess.Refresh()
                    if(-not $studioProcess.HasExited){throw 'Owned Studio process failed to exit'}
                }
            }
        }
        $studioProcess.Dispose()
    }
    $watch=[Diagnostics.Stopwatch]::StartNew()
    while($true){
        $games=@(Get-LiveGameProcesses)
        if($games.Count -eq 0){return}
        if(@($games|Where-Object {$_.Id -ne $ownedId}).Count -or $watch.ElapsedMilliseconds -ge 20000){
            throw 'A game process is still open; do not restore concurrently'
        }
        Start-Sleep -Milliseconds 250
    }
}
function Run-Test([string]$name,[string[]]$testArgs,[Diagnostics.Process]$studioProcess=$null){
    $out=Join-Path $evidence "$EvidencePrefix-$name.jsonl"
    $err=Join-Path $evidence "$EvidencePrefix-$name.stderr.txt"
    $argline=@($testArgs[0])+@($testArgs|Select-Object -Skip 1|ForEach-Object {'"'+$_+'"'})
    $priorSmokeTimeout=$env:KKSTUDIOSOCKET_SMOKE_TIMEOUT
    try {
        if($name -match '^(?:smoke|restart-smoke(?:-set-on|-observe-on|-baseline|-disabled)?)$'){$env:KKSTUDIOSOCKET_SMOKE_TIMEOUT=[string]$StartupTimeoutSeconds}
        $proc=Start-Process -FilePath $python -ArgumentList $argline -NoNewWindow -PassThru -RedirectStandardOutput $out -RedirectStandardError $err
    } finally {$env:KKSTUDIOSOCKET_SMOKE_TIMEOUT=$priorSmokeTimeout}
    $null=$proc.Handle
    $script:runnerTestIds+=@($proc.Id)
    $startTicks=$proc.StartTime.ToUniversalTime().Ticks.ToString()
    $timeout=if($name -eq 'config'){[Math]::Max(150,$TestTimeoutSeconds)*1000}elseif($name -match '^(?:smoke|restart-smoke(?:-set-on|-observe-on|-baseline|-disabled)?)$'){($StartupTimeoutSeconds+30)*1000}else{$TestTimeoutSeconds*1000}
    if($name -match '^(?:smoke|restart-smoke(?:-set-on|-observe-on|-baseline|-disabled)?)$' -and $null -ne $studioProcess){
        $watch=[Diagnostics.Stopwatch]::StartNew()
        $confirmed=$false
        try{
            while(-not $proc.WaitForExit(250) -and $watch.ElapsedMilliseconds -lt $timeout){
                if(-not $confirmed){$confirmed=Confirm-StudioLaunchDialog $studioProcess}
            }
        }catch{
            if(-not $proc.HasExited){Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue;$proc.WaitForExit(10000)|Out-Null}
            throw
        }
        $done=$proc.HasExited
    }else{$done=$proc.WaitForExit($timeout)}
    if(-not $done){
        Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
        $proc.WaitForExit(10000)|Out-Null
        throw "$name timed out"
    }
    if($proc.ExitCode -ne 0){
        Get-Content $out;Get-Content $err
        $message="$name failed ($($proc.ExitCode))"
        # Only explicitly scoped disposable stock-fixture regressions can use clean
        # assertion-failure release. Timeouts, unexpected errors, and other paths
        # remain fail-closed. A failed test is never recorded as a PASS.
        $eligible=($FocusNativeCharacter -and $env:KKSTUDIOSOCKET_VERIFY_LIGHT_TRACKER -ceq '1' -and $name -ceq 'light-manager-tracker') -or ($FocusNativeCharacterStatus -and $name -ceq 'native-character-status') -or
            ($FocusNativeOptionNested -and $name -ceq 'native-option-nested' -and ($env:KKSTUDIOSOCKET_VERIFY_GUIDE_DRAG -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_FK_ITEM -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_GUIDE_SNAP -ceq '1')) -or
            ($FocusNativeSound -and $name -ceq 'native-sound' -and $env:KKSTUDIOSOCKET_VERIFY_EXTERNAL_AUDIO -ceq '1') -or
            ($FocusNativeTimestampSave -and $name -ceq 'native-scene-timestamped-save') -or
            ($FocusNativeMapMob -and $name -ceq 'native-map-mob-color') -or
            ($FocusNativeMapPanel -and $name -ceq 'native-map-panel') -or
            ($FocusNativeAdd -and $name -ceq 'native-add-catalog' -and ($env:KKSTUDIOSOCKET_VERIFY_STOCK_PRIMITIVES -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_STOCK_MAPS -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_ORDINARY_ITEMS -ceq '1')) -or
            ($FocusNative -and $name -ceq 'native-scene-browser' -and ($env:KKSTUDIOSOCKET_VERIFY_SCENE_HIERARCHY -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_SCENE_MAP -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_SCENE_TRANSFORM -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_SCENE_VISIBILITY -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_SCENE_CAMERA_LIGHT -ceq '1' -or $env:KKSTUDIOSOCKET_VERIFY_SCENE_ROUTE -ceq '1')) -or
            ($FocusNativeItemVanilla -and $name -ceq 'native-item-vanilla') -or ($FocusNativeAdd -and $env:KKSTUDIOSOCKET_VERIFY_MATERIAL_LISTS -ceq '1' -and $name -ceq 'material-lists') -or ($FocusNativeAdd -and $env:KKSTUDIOSOCKET_VERIFY_MATERIAL_CLIPBOARD_EXTENDED -ceq '1' -and $name -ceq 'material-clipboard-extended') -or ($FocusNativeAdd -and $env:KKSTUDIOSOCKET_VERIFY_MATERIAL_PERSIST_SEARCH -ceq '1' -and $name -ceq 'material-persist-search') -or ($FocusNativeAdd -and $env:KKSTUDIOSOCKET_VERIFY_MATERIAL_GEOMETRY -ceq '1' -and $name -ceq 'material-geometry') -or ($FocusNativeAdd -and $env:KKSTUDIOSOCKET_VERIFY_MATERIAL_MOVE -ceq '1' -and $name -ceq 'material-move') -or ($FocusNativeToolbar -and $env:KKSTUDIOSOCKET_VERIFY_COPY_SELECTION -ceq '1' -and $name -ceq 'studio-copy-selection') -or ($FocusNativeAdd -and $env:KKSTUDIOSOCKET_VERIFY_CAMERA_TWEAKS -ceq '1' -and $name -ceq 'studio-camera-tweaks') -or ($windowResize -and $name -match '^studio-window-resize-(baseline|disabled|changed)$') -or ($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW -ceq '1' -and $env:KKSTUDIOSOCKET_VERIFY_FLOW_EXECUTION -ceq '1' -and $name -ceq 'flow-execution') -or ($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW -ceq '1' -and $env:KKSTUDIOSOCKET_VERIFY_FLOW_LISTS -ceq '1' -and $name -ceq 'flow-lists') -or ($FocusConfig -and $env:KKSTUDIOSOCKET_VERIFY_RUE_VISIBILITY -ceq '1' -and $env:KKSTUDIOSOCKET_VERIFY_RUE_SEARCH -ceq '1' -and $name -ceq 'rue-search') -or ($FocusConfig -and $env:KKSTUDIOSOCKET_VERIFY_CONFIG_DOUBLE -ceq '1' -and $name -ceq 'config-double') -or ($FocusNodes -and $nodesVertical -and $name -ceq 'nodes-geometry') -or ($FocusNodes -and $env:KKSTUDIOSOCKET_VERIFY_NODES_FACTOR_PERSISTENCE -ceq '1' -and $name -ceq 'nodes-factor-persistence')
        if($eligible -and
            $proc.HasExited -and $proc.ExitCode -eq 1 -and
            (Get-Content -LiteralPath $err -Raw) -match '(?m)^AssertionError:'){
            $script:knownTestFailure=[pscustomobject]@{test=$name;pid=$proc.Id;startTicks=$startTicks;exitCode=$proc.ExitCode;message=$message}
        }
        throw $message
    }
    if((Get-Item -LiteralPath $err).Length -ne 0){Get-Content $err;throw "$name produced stderr"}
    $pass=@(Get-Content $out|ForEach-Object {$_|ConvertFrom-Json}|Where-Object status -eq PASS)
    if($pass.Count -eq 0){throw "$name produced no verified assertion groups"}
    Write-Host "$name PASS assertions=$($pass.Count)"
}
$fixtureDir=Join-Path $backup 'scene-fixtures'
New-Item -ItemType Directory -Path $fixtureDir|Out-Null
$previousFixtureDir=$env:KKSTUDIOSOCKET_FIXTURE_DIR
function User-SceneManifest {
    @(Get-ChildItem -LiteralPath (Join-Path $game 'UserData\studio\scene') -Recurse -File | Sort-Object FullName | ForEach-Object {
        "$($_.FullName)|$($_.Length)|$((Get-FileHash -LiteralPath $_.FullName).Hash)"
    })
}
$sceneBefore=User-SceneManifest
$sceneBefore|Set-Content (Join-Path $backup 'user-scenes-before.txt') -Encoding UTF8
$navFixtureDir=Join-Path (Join-Path $game 'UserData\studio\scene') ('KKStudioSocket_Fixture_'+[Guid]::NewGuid().ToString('N'))
if(Test-Path -LiteralPath $navFixtureDir){throw 'Navigation fixture directory exists'}
New-Item -ItemType Directory -Path $navFixtureDir|Out-Null
$previousNavFixtureDir=$env:KKSTUDIOSOCKET_NAV_FIXTURE_DIR
$nativeFixtureDir=$null
$mediaFixtureName='KKStudioSocket_Fixture_'+[Guid]::NewGuid().ToString('N')+'.png'
$mediaFixtures=@()
function Media-Manifest {
    @(foreach($dir in @('bg','frame')){
        Get-ChildItem -LiteralPath (Join-Path $game ('UserData\'+$dir)) -File -Filter '*.png' | Sort-Object FullName | ForEach-Object {
            "$($_.FullName)|$($_.Length)|$((Get-FileHash -LiteralPath $_.FullName).Hash)"
        }
    })
}
$mediaBefore=Media-Manifest
$mediaBefore|Set-Content (Join-Path $backup "user-media-before.txt") -Encoding UTF8
$cardFixtureId='KKStudioSocket_Fixture_'+[Guid]::NewGuid().ToString('N')
$cardEnabled=$FocusNativeRegistration -or $FocusNativeCharacter -or $FocusNativeCharacterStatus -or $FocusMaterialCharacter -or @($PSBoundParameters.Keys|Where-Object {$_ -like 'Focus*'}).Count -eq 0
function Card-Manifest {
    @(foreach($sex in @('male','female')){
        Get-ChildItem -LiteralPath (Join-Path $game ('UserData\chara\'+$sex)) -Recurse -File -Filter '*.png' | Sort-Object FullName | ForEach-Object {
            "$($_.FullName)|$($_.Length)|$((Get-FileHash -LiteralPath $_.FullName).Hash)"
        }
    })
}
$cardBefore=if($cardEnabled){Card-Manifest}else{@()}
$audioEnabled=$env:KKSTUDIOSOCKET_VERIFY_EXTERNAL_AUDIO -ceq '1'
$audioFixture=$null
$audioHash=$null
$previousAudioName=$env:KKSTUDIOSOCKET_AUDIO_FIXTURE_NAME
$audioRoot=Join-Path $game 'UserData\audio'
function Audio-Manifest {
    @(Get-ChildItem -LiteralPath $audioRoot -File -Filter '*.wav' | Sort-Object FullName | ForEach-Object {
        "$($_.Name)|$($_.Length)|$((Get-FileHash -LiteralPath $_.FullName).Hash)"
    })
}
$audioBefore=if($audioEnabled){Audio-Manifest}else{@()}
$previousCardId=$env:KKSTUDIOSOCKET_CARD_FIXTURE_ID
$p=$null
$screenBefore=$null
$screenRegistryPath='HKCU:\Software\illusion\Koikatu\CharaStudio'
function Get-NodesScreenPreferences {
    $key=Get-Item -LiteralPath $screenRegistryPath -ErrorAction Stop
    try{
        $items=@($key.GetValueNames()|Where-Object {$_ -like 'Screenmanager *'}|Sort-Object|ForEach-Object {
            if($key.GetValueKind($_) -ne [Microsoft.Win32.RegistryValueKind]::DWord){throw 'Unexpected Screenmanager registry value kind'}
            [pscustomobject]@{Name=$_;Value=[int]$key.GetValue($_);Kind='DWord'}
        })
        if($items.Count -lt 3){throw 'Expected existing native Screenmanager preferences'}
        return $items
    }finally{$key.Close()}
}
try{
    if($FocusNativeMedia -or @($PSBoundParameters.Keys|Where-Object {$_ -like 'Focus*'}).Count -eq 0){
    Add-Type -AssemblyName System.Drawing
    foreach($entry in @(@{Dir='bg';Width=13;Height=17},@{Dir='frame';Width=19;Height=23})){
        $path=Join-Path (Join-Path $game ('UserData\'+$entry.Dir)) $mediaFixtureName
        $stream=[IO.File]::Open($path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
        $record=[pscustomobject]@{Path=$path;Hash=$null}
        $mediaFixtures+= $record
        try{
            $bitmap=New-Object System.Drawing.Bitmap($entry.Width,$entry.Height)
            try{
                for($x=0;$x -lt $entry.Width;$x++){for($y=0;$y -lt $entry.Height;$y++){$bitmap.SetPixel($x,$y,[Drawing.Color]::FromArgb(255,($x*11)%255,($y*13)%255,117))}}
                $bitmap.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
            }finally{$bitmap.Dispose()}
        }finally{$stream.Dispose()}
        $record.Hash=(Get-FileHash -LiteralPath $path).Hash
    }
    }
    if($VerifyNativePoseDat){
        $poseConfig=Join-Path $game $poseConfigRel
        $row=@($rows|Where-Object Path -ceq $poseConfig)
        if($row.Count -ne 1 -or -not $row[0].Present -or (Get-FileHash -LiteralPath $poseConfig).Hash -cne $row[0].SHA256){throw 'Exact original PoseTools config backup required'}
        $config=[IO.File]::ReadAllText($poseConfig)
        $pattern='(?m)^Save pose data as png = (true|false)(?=\r?$)'
        if([regex]::Matches($config,$pattern).Count -ne 1){throw 'Unknown PoseTools PNG configuration layout'}
        [IO.File]::WriteAllText($poseConfig,[regex]::Replace($config,$pattern,'Save pose data as png = false'),[Text.UTF8Encoding]::new($false))
        Write-Host 'PoseTools DAT fixture mode: exact original config backed up for terminal restoration'
    }
    if($FocusNativeItemVanilla){
        $kkusConfig=Join-Path $game $kkusConfigRel
        $original=@($rows|Where-Object Path -eq $kkusConfig)
        if($original.Count -ne 1 -or !$original[0].Present -or (Get-FileHash -LiteralPath $kkusConfig).Hash -cne $original[0].SHA256){throw 'KKUS original configuration changed'}
        $config=[IO.File]::ReadAllText($kkusConfig)
        $pattern='(?m)^Add search boxes to Studio = true(?=\r?$)'
        if([regex]::Matches($config,$pattern).Count -ne 1){throw 'Expected exact enabled KKUS catalog setting'}
        [IO.File]::WriteAllText($kkusConfig,[regex]::Replace($config,$pattern,'Add search boxes to Studio = false'),[Text.UTF8Encoding]::new($false))
        Write-Host 'KKUS native catalog fixture mode: only exact search setting disabled; original backed up'
    }
    if($audioEnabled){
        $dir=Get-Item -LiteralPath $audioRoot
        if(!$dir.PSIsContainer -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Invalid audio fixture root'}
        $name='KKStudioSocket_Fixture_'+[Guid]::NewGuid().ToString('N')+'.wav'
        $path=Join-Path $audioRoot $name
        $stream=[IO.File]::Open($path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
        $audioFixture=$path
        try{
            $b=New-Object IO.BinaryWriter($stream)
            try{
                $bytes=[byte[]]::new(160000)
                $b.Write([Text.Encoding]::ASCII.GetBytes('RIFF'));$b.Write([uint32]($bytes.Length+36))
                $b.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt '));$b.Write([uint32]16)
                $b.Write([uint16]1);$b.Write([uint16]1);$b.Write([uint32]16000);$b.Write([uint32]32000)
                $b.Write([uint16]2);$b.Write([uint16]16)
                $b.Write([Text.Encoding]::ASCII.GetBytes('data'));$b.Write([uint32]$bytes.Length);$b.Write($bytes)
            }finally{$b.Dispose()}
        }finally{$stream.Dispose()}
        $audioHash=(Get-FileHash -LiteralPath $audioFixture).Hash
        $env:KKSTUDIOSOCKET_AUDIO_FIXTURE_NAME=$name
        Write-Host "Owned silent WAV fixture SHA256: $audioHash"
    }
    if($cardEnabled){$env:KKSTUDIOSOCKET_CARD_FIXTURE_ID=$cardFixtureId}
    $env:KKSTUDIOSOCKET_NAV_FIXTURE_DIR=$navFixtureDir
    $nativeFixtureDir=Join-Path (Join-Path $game 'UserData\studio\scene') ('KKStudioSocket_Fixture_'+[Guid]::NewGuid().ToString('N'))
    if(Test-Path -LiteralPath $nativeFixtureDir){throw 'Native fixture directory exists'}
    New-Item -ItemType Directory -Path $nativeFixtureDir|Out-Null
    $previousBetterSceneFixture=$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE
    if($env:KKSTUDIOSOCKET_VERIFY_BETTER_SCENE_FIXTURE -ceq '1'){$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE=$nativeFixtureDir}
    $env:KKSTUDIOSOCKET_FIXTURE_DIR=$fixtureDir
    if($nodesVertical){
        $screenBefore=@(Get-NodesScreenPreferences)
        $screenBefore|ConvertTo-Json -Depth 3|Set-Content -LiteralPath (Join-Path $backup 'nodes-screen-preferences.json') -Encoding UTF8
    }
    try{if($ShowStartupDialog){$p=Start-Process -FilePath (Join-Path $game 'CharaStudio.exe') -ArgumentList '-show-screen-selector' -WorkingDirectory $game -PassThru}else{$p=Start-Process -FilePath (Join-Path $game 'CharaStudio.exe') -WorkingDirectory $game -PassThru}}finally{$env:KKSTUDIOSOCKET_FIXTURE_DIR=$previousFixtureDir;$env:KKSTUDIOSOCKET_NAV_FIXTURE_DIR=$previousNavFixtureDir;$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE=$previousBetterSceneFixture}
    $script:runnerStudioIds+=@($p.Id)
    $p.Id|Set-Content bin\agent-studio.pid
    Run-Test 'smoke' @('tests\smoke.py') $p
    if($env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR){Run-Test 'videoexport-compatibility' @('tests\videoexport_compatibility.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -ceq 'r21.2-compatible' -and $env:KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_WINDOW -ceq '1'){Run-Test 'videoexport-window' @('tests\videoexport_window.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -ceq 'r21.2-compatible' -and $env:KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_CAPTURE -ceq '1'){Run-Test 'videoexport-capture-settings' @('tests\videoexport_capture_settings.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -ceq 'r21.2-compatible' -and $env:KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_SECTIONS -ceq '1'){Run-Test 'videoexport-sections' @('tests\videoexport_sections.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -ceq 'r21.2-compatible' -and $env:KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_SOURCE_SETTINGS -ceq '1'){Run-Test 'videoexport-source-settings' @('tests\videoexport_source_settings.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -ceq 'r21.2-compatible' -and $env:KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_MP4 -ceq '1'){Run-Test 'videoexport-mp4-settings' @('tests\videoexport_mp4_settings.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -ceq 'r21.2-compatible' -and $env:KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_FORMATS -ceq '1'){Run-Test 'videoexport-format-settings' @('tests\videoexport_format_settings.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -ceq 'r21.2-compatible' -and $env:KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_AUDIO -ceq '1'){Run-Test 'videoexport-audio-settings' @('tests\videoexport_audio_settings.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -ceq 'r21.2-compatible' -and $env:KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_RECORDING -ceq '1'){Run-Test 'videoexport-recording-fixture' @('tests\videoexport_recording_fixture.py')}
    if($env:KKSTUDIOSOCKET_VERIFY_BETTER_SCENE_LOADER -ceq '1'){
        Run-Test 'better-scene-loader-window' @('tests\better_scene_loader_window.py',(Join-Path $evidence "$EvidencePrefix-live-registry.json"))
        if($env:KKSTUDIOSOCKET_VERIFY_BETTER_SCENE_FIXTURE -ceq '1'){Run-Test 'better-scene-loader-fixture' @('tests\better_scene_loader_fixture.py',$nativeFixtureDir)}
    }
    if($FocusConfig -and $env:KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR -ceq 'r21.2-compatible' -and $env:KKSTUDIOSOCKET_VERIFY_SCREENCAP_SETTINGS -ceq '1'){Run-Test 'screencap-resolution-config' @('tests\screencap_resolution_config.py',(Join-Path $game 'BepInEx\config\com.bepis.bepinex.screenshotmanager.cfg'))}
    if($FocusNativeExit){
        Run-Test 'native-exit' @('tests\native_exit_ui.py')
        if(-not $p.WaitForExit(30000)){throw 'Native Yes did not terminate the owned Studio process'}
        if($p.ExitCode -ne 0){throw "Native exit returned $($p.ExitCode)"}
        if(Get-NetTCPConnection -LocalPort 8765 -State Listen -ErrorAction SilentlyContinue){throw 'Listener remains after native exit'}
        '{"test":"native_exit_confirm_process_exit","status":"PASS","exitCode":0,"portListening":false}' | Set-Content (Join-Path $evidence "$EvidencePrefix-native-exit-terminal.jsonl") -Encoding UTF8
        Write-Host 'native-exit-terminal PASS assertions=1'
    }elseif($FocusMaterialCharacter){Run-Test 'material-character-scope' @('tests\material_editor_character_scope.py',$cardFixtureId,$fixtureDir,$game);Run-Test 'material' @('tests\material_editor_ui.py')}elseif($FocusNativeRegistration){Run-Test 'native-voice-registration' @('tests\native_voice_registration.py',$cardFixtureId,$fixtureDir,$game)}elseif($FocusNativeCharacterStatus){Run-Test 'native-character-status' @('tests\native_character_status.py',$cardFixtureId,$fixtureDir,$game)}elseif($FocusNativeCharacter){if($env:KKSTUDIOSOCKET_VERIFY_LIGHT_TRACKER -ceq '1'){Run-Test 'light-manager-tracker' @('tests\light_manager_tracker.py',$cardFixtureId,$fixtureDir,$game)}else{Run-Test 'native-character-browser' @('tests\native_character_browser.py',$cardFixtureId,$fixtureDir,$game)}}elseif($FocusNativeMedia){Run-Test 'native-add-media' @('tests\native_add_media.py',$mediaFixtureName);Run-Test 'native-add-catalog' @('tests\native_add_catalog.py')}elseif($FocusNativeAdd -and !$windowResize){Run-Test 'native-add-catalog' @('tests\native_add_catalog.py');if($env:KKSTUDIOSOCKET_VERIFY_MATERIAL_LISTS -ceq '1'){Run-Test 'material-lists' @('tests\material_editor_lists.py')};if($env:KKSTUDIOSOCKET_VERIFY_MATERIAL_CLIPBOARD_EXTENDED -ceq '1'){Run-Test 'material-clipboard-extended' @('tests\material_editor_clipboard_extended.py')};if($env:KKSTUDIOSOCKET_VERIFY_MATERIAL_PERSIST_SEARCH -ceq '1'){Run-Test 'material-persist-search' @('tests\material_editor_persist_search.py',(Join-Path $game 'BepInEx\config\com.deathweasel.bepinex.materialeditor.cfg'))};if($env:KKSTUDIOSOCKET_VERIFY_MATERIAL_GEOMETRY -ceq '1'){Run-Test 'material-geometry' @('tests\material_editor_geometry.py',(Join-Path $game 'BepInEx\config\com.deathweasel.bepinex.materialeditor.cfg'))};if($env:KKSTUDIOSOCKET_VERIFY_MATERIAL_MOVE -ceq '1'){Run-Test 'material-move' @('tests\material_editor_move.py')};if($env:KKSTUDIOSOCKET_VERIFY_CAMERA_TWEAKS -ceq '1'){Run-Test 'studio-camera-tweaks' @('tests\studio_camera_tweaks.py',(Join-Path $game 'BepInEx\config\StudioCameraTweaks.cfg'))}}elseif($FocusNativeItemVanilla){Run-Test 'native-item-vanilla' @('tests\native_add_catalog.py','--vanilla')}elseif($FocusNativeRouteEdit){Run-Test 'native-route-edit' @('tests\native_route_edit.py');Run-Test 'native-route-playback' @('tests\native_route_playback.py')}elseif($FocusNativeOptionNested){Run-Test 'native-option-nested' @('tests\native_option_nested.py')}elseif($FocusNativeOptionLight){Run-Test 'native-option-light' @('tests\native_option_light.py');Run-Test 'native-config-colors' @('tests\native_config_colors.py')}elseif($FocusNativeSound){Run-Test 'native-sound' @('tests\native_sound_ui.py');Run-Test 'native-config-audio' @('tests\native_config_audio.py')}elseif($FocusNativeSystem){Run-Test 'native-system' @('tests\native_system_ui.py');Run-Test 'native-system-advanced' @('tests\native_system_advanced.py')}elseif($FocusNativeToolbar){Run-Test 'native-workspace-toolbar' @('tests\native_workspace_toolbar.py');Run-Test 'native-hierarchy' @('tests\native_workspace_hierarchy.py');if($env:KKSTUDIOSOCKET_VERIFY_COPY_SELECTION -ceq '1'){Run-Test 'studio-copy-selection' @('tests\studio_copy_selection.py',(Join-Path $game 'BepInEx\config\org.njaecha.plugins.selectnewobjectoncopy.cfg'))}}elseif($FocusNativeIntegration){
        Run-Test 'gebo-config' @('tests\gebo_scene_config.py')
        Run-Test 'browser-folders-nested' @('tests\browser_folders_nested.py',$navFixtureDir)
        Run-Test 'native-scene-init' @('tests\native_scene_init.py')
        Run-Test 'native-scene-delete' @('tests\native_scene_delete.py',$nativeFixtureDir);Run-Test 'native-scene-browser' @('tests\native_scene_browser.py',$nativeFixtureDir)
        Run-Test 'gebo-camera-navigation' @('tests\gebo_camera_navigation.py')
    }elseif($windowResize){
        $resizeCfg=Join-Path $game 'BepInEx\config\StudioWindowResize.cfg'
        foreach($phase in @('baseline','disabled','changed')){
            Run-Test ('studio-window-resize-'+$phase) @('tests\studio_window_resize.py',$phase,$resizeCfg,(Join-Path $evidence $EvidencePrefix))
            if($phase -eq 'changed'){break}
            Close-OwnedStudio $p;$p=$null
            if(Get-NetTCPConnection -LocalPort 8765 -State Listen -ErrorAction SilentlyContinue){throw 'Listener remained after resize session'}
            $firstLog=Join-Path $game 'BepInEx\LogOutput.log'
            $firstUnity=Join-Path $game 'CharaStudio_Data\output_log.txt'
            $firstErrors=@(Get-Content $firstLog|Where-Object {$_ -match '\[Error|\[Fatal|MissingMethodException|TypeLoadException|Could not load'})
            $firstUnityErrors=@(Get-Content $firstUnity|Where-Object {$_ -match '(^|\s)(NullReferenceException|MissingReferenceException|IndexOutOfRangeException|ArgumentException|InvalidOperationException|TypeLoadException|MissingMethodException)(:|\s|$)'})
            Get-Content $firstLog|Where-Object {$_ -match 'Loading \[|Chainloader startup complete|KKStudioSocket|StudioWindowResize|\[Error|\[Fatal|MissingMethodException|TypeLoadException|Could not load'}|Set-Content (Join-Path $evidence "$EvidencePrefix-$phase-runtime.log") -Encoding UTF8
            $firstUnityErrors|Set-Content (Join-Path $evidence "$EvidencePrefix-$phase-unity-exceptions.log") -Encoding UTF8
            if($firstErrors.Count -or $firstUnityErrors.Count){throw 'Intermediate resize runtime diagnostics'}
            Write-Host "Resize phase $phase closed; matched errors 0/0"
            $env:KKSTUDIOSOCKET_NAV_FIXTURE_DIR=$navFixtureDir
            $env:KKSTUDIOSOCKET_FIXTURE_DIR=$fixtureDir
            try{$p=Start-Process -FilePath (Join-Path $game 'CharaStudio.exe') -WorkingDirectory $game -PassThru}finally{$env:KKSTUDIOSOCKET_FIXTURE_DIR=$previousFixtureDir;$env:KKSTUDIOSOCKET_NAV_FIXTURE_DIR=$previousNavFixtureDir}
            $script:runnerStudioIds+=@($p.Id)
            $p.Id|Set-Content bin\agent-studio.pid
            Run-Test ('restart-smoke-'+$phase) @('tests\smoke.py') $p
        }
    }elseif($FocusNativeStartupLoad){
        $optionPath=Join-Path $game 'UserData\studio\option.xml'
        # Require the known baseline, never overwrite an unexpected option at entry.
        if(([xml](Get-Content -LiteralPath $optionPath -Raw)).SelectSingleNode('//startupLoad').InnerText -ne 'False'){throw 'Startup-load focused test requires initial False'}
        foreach($phase in @('set-on','observe-on','observe-off')){
            Run-Test ('native-startup-load-'+$phase) @('tests\native_startup_load.py',$phase)
            if($phase -eq 'observe-off'){break}
            if(!$p.WaitForExit(30000) -or $p.ExitCode -ne 0){throw 'Native startup-load exit did not complete cleanly'}
            Close-OwnedStudio $p;$p=$null
            if(Get-NetTCPConnection -LocalPort 8765 -State Listen -ErrorAction SilentlyContinue){throw 'Listener remained after native exit'}
            $expected=if($phase -eq 'set-on'){'True'}else{'False'}
            if(([xml](Get-Content -LiteralPath $optionPath -Raw)).SelectSingleNode('//startupLoad').InnerText -ne $expected){throw 'Native option serialization mismatch'}
            $firstLog=Join-Path $game 'BepInEx\LogOutput.log'
            $firstUnity=Join-Path $game 'CharaStudio_Data\output_log.txt'
            $firstErrors=@(Get-Content $firstLog|Where-Object {$_ -match '\[Error|\[Fatal|MissingMethodException|TypeLoadException|Could not load'})
            $firstUnityErrors=@(Get-Content $firstUnity|Where-Object {$_ -match '(^|\s)(NullReferenceException|MissingReferenceException|IndexOutOfRangeException|ArgumentException|InvalidOperationException|TypeLoadException|MissingMethodException)(:|\s|$)'})
            Get-Content $firstLog|Where-Object {$_ -match 'Loading \[|Chainloader startup complete|KKStudioSocket|\[Error|\[Fatal|MissingMethodException|TypeLoadException|Could not load'}|Set-Content (Join-Path $evidence "$EvidencePrefix-$phase-runtime.log") -Encoding UTF8
            $firstUnityErrors|Set-Content (Join-Path $evidence "$EvidencePrefix-$phase-unity-exceptions.log") -Encoding UTF8
            if($firstErrors.Count -or $firstUnityErrors.Count){throw 'Intermediate restart runtime diagnostics'}
            Write-Host "Native exit persisted startupLoad=$expected; matched errors 0/0"
            $env:KKSTUDIOSOCKET_NAV_FIXTURE_DIR=$navFixtureDir
            $previousBetterSceneFixture=$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE
    if($env:KKSTUDIOSOCKET_VERIFY_BETTER_SCENE_FIXTURE -ceq '1'){$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE=$nativeFixtureDir}
    $env:KKSTUDIOSOCKET_FIXTURE_DIR=$fixtureDir
            try{$p=Start-Process -FilePath (Join-Path $game 'CharaStudio.exe') -WorkingDirectory $game -PassThru}finally{$env:KKSTUDIOSOCKET_FIXTURE_DIR=$previousFixtureDir;$env:KKSTUDIOSOCKET_NAV_FIXTURE_DIR=$previousNavFixtureDir;$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE=$previousBetterSceneFixture}
            $script:runnerStudioIds+=@($p.Id)
            $p.Id|Set-Content bin\agent-studio.pid
            Run-Test ('restart-smoke-'+$phase) @('tests\smoke.py') $p
        }
    }elseif($FocusNativeMapPanel){Run-Test 'native-map-panel' @('tests\native_map_panel.py',$game)
    }elseif($FocusNativeMapMob){Run-Test 'native-map-mob-color' @('tests\native_map_mob_color.py',$game)
    }elseif($FocusNativeTimestampSave){Run-Test 'native-scene-timestamped-save' @('tests\native_scene_timestamped_save.py',$nativeFixtureDir)
    }elseif($FocusNative){Run-Test 'native-scene-init' @('tests\native_scene_init.py');Run-Test 'native-scene-delete' @('tests\native_scene_delete.py',$nativeFixtureDir);Run-Test 'native-scene-browser' @('tests\native_scene_browser.py',$nativeFixtureDir)}else{
    if((-not $FocusGeBo -or $FocusSceneSettings) -and -not $FocusAddonLite -and -not $FocusTimeline -and -not $FocusRenderer -and -not $FocusLifetime -and -not $FocusProjectorCatalog -and -not $FocusNodes -and -not $FocusQuickAccess -and -not $FocusPostMaterial -and -not $FocusConfig){Run-Test 'scene-settings-category' @('tests\scene_settings_category.py')}
    if($FocusAddonLite){Run-Test 'studio-addon-multi' @('tests\studio_addon_lite_multi.py')}
    if($FocusNodes){Run-Test 'nodes-lookat' @('tests\nodes_constraints_lookat.py');Run-Test 'nodes-lifecycle' @('tests\nodes_constraints_lifecycle.py');Run-Test 'nodes-channel' @('tests\nodes_constraints_channel_advanced.py')}
    if($FocusNodes -and $env:KKSTUDIOSOCKET_VERIFY_NODES_GEOMETRY -ceq '1'){Run-Test 'nodes-geometry' @('tests\nodes_constraints_geometry.py')}
    if($FocusNodes -and $env:KKSTUDIOSOCKET_VERIFY_NODES_FACTOR_PERSISTENCE -ceq '1'){Run-Test 'nodes-factor-persistence' @('tests\nodes_constraints_factor_persistence.py')}
    if($FocusNodes -and $env:KKSTUDIOSOCKET_VERIFY_NODES_RELEASE -ceq '1'){Run-Test 'nodes' @('tests\nodes_constraints_ui.py');Run-Test 'nodes-draft' @('tests\nodes_constraints_draft.py');Run-Test 'nodes-advanced' @('tests\nodes_constraints_advanced.py');Run-Test 'nodes-persistence' @('tests\nodes_constraints_persistence.py')}
    if($FocusProjectorCatalog){Run-Test 'projector-catalog' @('tests\renderer_projector_catalog.py')}
    if($FocusConfig){Run-Test 'config' @('tests\configuration_manager_ui.py',(Join-Path $game 'BepInEx\config\MarC0.FPSCounter.cfg'));Run-Test 'scalar' @('tests\configuration_manager_scalar.py',(Join-Path $game 'BepInEx\config'));Run-Test 'shortcut' @('tests\configuration_manager_shortcut.py',(Join-Path $game 'BepInEx\config\MarC0.FPSCounter.cfg'));Run-Test 'flags-string' @('tests\configuration_manager_flags_string.py',(Join-Path $game 'BepInEx\config\com.bepis.bepinex.screenshotmanager.cfg'))}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_VERIFY_CONFIG_DOUBLE -ceq '1'){Run-Test 'config-double' @('tests\configuration_manager_double.py',(Join-Path $game 'BepInEx\config\KKStudioSocket.cfg'))}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_VERIFY_CONFIG_SCROLL -ceq '1'){Run-Test 'config-scroll' @('tests\configuration_manager_scroll.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_VERIFY_CONFIG_GEOMETRY -ceq '1'){Run-Test 'config-geometry' @('tests\configuration_manager_geometry.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_VERIFY_RUE_VISIBILITY -ceq '1'){Run-Test 'rue-visibility' @('tests\runtime_unity_editor_visibility.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_VERIFY_RUE_VISIBILITY -ceq '1' -and $env:KKSTUDIOSOCKET_VERIFY_RUE_SEARCH -ceq '1'){Run-Test 'rue-search' @('tests\runtime_unity_editor_search.py')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_VERIFY_ITEM_LAYER_SHORTCUT -ceq '1'){Run-Test 'item-layer-shortcut' @('tests\configuration_manager_shortcut.py',(Join-Path $game 'BepInEx\config\keelhauled.itemlayeredit.cfg'),'itemLayerEdit')}
    if($FocusConfig -and $env:KKSTUDIOSOCKET_VERIFY_ITEM_LAYER_HETEROGENEOUS -ceq '1'){Run-Test 'item-layer-multi' @('tests\item_layer_edit_multi.py');Run-Test 'item-layer-heterogeneous' @('tests\item_layer_edit_heterogeneous.py')}
    if($FocusQuickAccess){Run-Test 'quickaccess' @('tests\quick_access_box_ui.py');Run-Test 'quickaccess-scroll' @('tests\quick_access_box_scroll.py');Run-Test 'quickaccess-grouping' @('tests\quick_access_box_mod_grouping.py')}
    if($FocusLifetime){Run-Test 'quickaccess' @('tests\quick_access_box_ui.py');Run-Test 'renderer-editor' @('tests\renderer_editor_ui.py');Run-Test 'renderer-material' @('tests\renderer_editor_material.py');Run-Test 'renderer-enum' @('tests\renderer_editor_enum.py')}
    if($FocusRenderer){Run-Test 'renderer-editor' @('tests\renderer_editor_ui.py');Run-Test 'renderer-material' @('tests\renderer_editor_material.py');Run-Test 'renderer-enum' @('tests\renderer_editor_enum.py')}
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_TOOLBAR -ceq '1'){Run-Test 'timeline-toolbar' @('tests\timeline_toolbar.py')}
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW -ceq '1'){Run-Test 'timeline-flow' @('tests\timeline_flow_control.py')}
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW -ceq '1' -and $env:KKSTUDIOSOCKET_VERIFY_FLOW_EXECUTION -ceq '1'){Run-Test 'flow-execution' @('tests\timeline_flow_execution.py',(Join-Path $game 'BepInEx\LogOutput.log'))}
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW -ceq '1' -and $env:KKSTUDIOSOCKET_VERIFY_FLOW_LISTS -ceq '1'){Run-Test 'flow-lists' @('tests\timeline_flow_lists.py')}
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_ROOT_EDITOR -ceq '1'){Run-Test 'timeline-root-editor' @('tests\timeline_root_editor.py')}
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_SCROLL -ceq '1'){Run-Test 'timeline-scroll' @('tests\timeline_scroll.py')}
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_RESIZE -ceq '1'){Run-Test 'timeline-resize' @('tests\timeline_resize.py')}
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_SINGLE_FILES -ceq '1'){Run-Test 'timeline-single-files' @('tests\timeline_single_files.py',(Join-Path $game 'BepInEx\plugins\Timeline\Single Files'))}
    if($FocusTimeline){Run-Test 'timeline-clipboard' @('tests\timeline_clipboard.py');Run-Test 'timeline-nested' @('tests\timeline_nested_groups.py');Run-Test 'timeline-trim' @('tests\timeline_appearance_trim.py');Run-Test 'timeline-persistence' @('tests\timeline_persistence.py')}
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_LIGHT_LIFETIME -ceq '1'){
        Run-Test 'native-lighting' @('tests\native_lighting_ui.py')
        Run-Test 'native-light-persistence' @('tests\native_lighting_persistence.py')
    }
    if($FocusTimeline -and $env:KKSTUDIOSOCKET_VERIFY_TIMELINE_RELEASE -ceq '1'){
        Run-Test 'timeline' @('tests\timeline_ui.py')
        Run-Test 'transform' @('tests\timeline_root_transform.py')
        Run-Test 'editor' @('tests\timeline_keyframe_editor.py')
        Run-Test 'timeline-filter' @('tests\timeline_filter_ui.py')
        Run-Test 'curve-points' @('tests\timeline_curve_points.py')
        Run-Test 'timeline-multi-speed' @('tests\timeline_multi_speed.py')
        Run-Test 'timeline-groups-cross' @('tests\timeline_groups_cross_tracks.py')
    }
    if(-not $FocusSceneSettings -and -not $FocusAddonLite -and -not $FocusTimeline -and -not $FocusRenderer -and -not $FocusLifetime -and -not $FocusProjectorCatalog -and -not $FocusNodes -and -not $FocusQuickAccess -and -not $FocusConfig){
    if(-not $FocusPostMaterial){
    Run-Test 'gebo-config' @('tests\gebo_scene_config.py')
    Run-Test 'browser-folders-nested' @('tests\browser_folders_nested.py',$navFixtureDir)
    }
    if(-not $FocusGeBo){
    if(-not $FocusPostMaterial){
    Run-Test 'native-workspace' @('tests\native_workspace_ui.py')
    Run-Test 'native-scene-init' @('tests\native_scene_init.py')
    Run-Test 'native-scene-delete' @('tests\native_scene_delete.py',$nativeFixtureDir);Run-Test 'native-scene-browser' @('tests\native_scene_browser.py',$nativeFixtureDir)
    if($env:KKSTUDIOSOCKET_VERIFY_TIMESTAMP_SAVE -ceq '1'){Run-Test 'native-scene-timestamped-save' @('tests\native_scene_timestamped_save.py',$nativeFixtureDir)}
    Run-Test 'native-system' @('tests\native_system_ui.py')
    Run-Test 'native-system-advanced' @('tests\native_system_advanced.py')
    Run-Test 'native-sound' @('tests\native_sound_ui.py')
    Run-Test 'native-config-audio' @('tests\native_config_audio.py')
    Run-Test 'native-option-light' @('tests\native_option_light.py')
    Run-Test 'native-config-colors' @('tests\native_config_colors.py')
    if($env:KKSTUDIOSOCKET_VERIFY_MAP_MOB -ceq '1'){Run-Test 'native-map-mob-color' @('tests\native_map_mob_color.py',$game)}
    if($env:KKSTUDIOSOCKET_VERIFY_MAP_PANEL -ceq '1'){Run-Test 'native-map-panel' @('tests\native_map_panel.py',$game)}
    Run-Test 'native-option-nested' @('tests\native_option_nested.py')
    Run-Test 'native-route-edit' @('tests\native_route_edit.py')
    Run-Test 'native-route-playback' @('tests\native_route_playback.py')
    Run-Test 'native-character-browser' @('tests\native_character_browser.py',$cardFixtureId,$fixtureDir,$game)
    Run-Test 'native-character-status' @('tests\native_character_status.py',$cardFixtureId,$fixtureDir,$game)
    Run-Test 'native-voice-registration' @('tests\native_voice_registration.py',$cardFixtureId,$fixtureDir,$game)
    Run-Test 'native-add-catalog' @('tests\native_add_catalog.py')
    Run-Test 'native-add-media' @('tests\native_add_media.py',$mediaFixtureName)
    Run-Test 'native-hierarchy' @('tests\native_workspace_hierarchy.py')
    Run-Test 'native-workspace-toolbar' @('tests\native_workspace_toolbar.py')
    Run-Test 'native-lighting' @('tests\native_lighting_ui.py')
    Run-Test 'custom-masking' @('tests\studio_custom_masking_ui.py')
    Run-Test 'light-manager' @('tests\light_manager_ui.py')
    Run-Test 'item-layer-multi' @('tests\item_layer_edit_multi.py')
    Run-Test 'config' @('tests\configuration_manager_ui.py',(Join-Path $game 'BepInEx\config\MarC0.FPSCounter.cfg'))
    Run-Test 'scalar' @('tests\configuration_manager_scalar.py',(Join-Path $game 'BepInEx\config'))
    Run-Test 'shortcut' @('tests\configuration_manager_shortcut.py',(Join-Path $game 'BepInEx\config\MarC0.FPSCounter.cfg'))
    Run-Test 'flags-string' @('tests\configuration_manager_flags_string.py',(Join-Path $game 'BepInEx\config\com.bepis.bepinex.screenshotmanager.cfg'))
    Run-Test 'timeline' @('tests\timeline_ui.py')
    Run-Test 'transform' @('tests\timeline_root_transform.py')
    Run-Test 'editor' @('tests\timeline_keyframe_editor.py')
    Run-Test 'timeline-filter' @('tests\timeline_filter_ui.py')
    Run-Test 'curve-points' @('tests\timeline_curve_points.py')
    Run-Test 'timeline-multi-speed' @('tests\timeline_multi_speed.py')
    Run-Test 'timeline-groups-cross' @('tests\timeline_groups_cross_tracks.py')
    Run-Test 'timeline-clipboard' @('tests\timeline_clipboard.py')
    Run-Test 'timeline-nested' @('tests\timeline_nested_groups.py')
    Run-Test 'timeline-trim' @('tests\timeline_appearance_trim.py')
    Run-Test 'quickaccess' @('tests\quick_access_box_ui.py')
    Run-Test 'quickaccess-scroll' @('tests\quick_access_box_scroll.py')
    Run-Test 'quickaccess-grouping' @('tests\quick_access_box_mod_grouping.py')
    Run-Test 'material-character-scope' @('tests\material_editor_character_scope.py',$cardFixtureId,$fixtureDir,$game)
    Run-Test 'material' @('tests\material_editor_ui.py')
    Run-Test 'material-clipboard' @('tests\material_editor_clipboard.py')
    }
    Run-Test 'material-persistence' @('tests\material_editor_persistence.py')
    Run-Test 'material-persistence-extended' @('tests\material_editor_persistence_extended.py')
    Run-Test 'material-identity' @('tests\material_editor_identity_persistence.py')
    Run-Test 'nodes' @('tests\nodes_constraints_ui.py')
    Run-Test 'nodes-draft' @('tests\nodes_constraints_draft.py')
    Run-Test 'nodes-advanced' @('tests\nodes_constraints_advanced.py')
    Run-Test 'nodes-channel' @('tests\nodes_constraints_channel_advanced.py')
    Run-Test 'nodes-persistence' @('tests\nodes_constraints_persistence.py')
    Run-Test 'nodes-lookat' @('tests\nodes_constraints_lookat.py')
    Run-Test 'nodes-lifecycle' @('tests\nodes_constraints_lifecycle.py')
    Run-Test 'item-layer' @('tests\item_layer_edit_ui.py')
    Run-Test 'scene-settings-layer' @('tests\scene_settings_layer_persistence.py')
    Run-Test 'renderer-editor' @('tests\renderer_editor_ui.py')
    Run-Test 'renderer-material' @('tests\renderer_editor_material.py')
    Run-Test 'renderer-enum' @('tests\renderer_editor_enum.py')
    Run-Test 'studio-addon-lite' @('tests\studio_addon_lite_ui.py')
    Run-Test 'studio-addon-history' @('tests\studio_addon_lite_history.py')
    Run-Test 'studio-addon-multi' @('tests\studio_addon_lite_multi.py')
    Run-Test 'camera-frame-mask' @('tests\camera_frame_mask_ui.py')
    Run-Test 'discovery' @('tests\plugin_discovery.py','docs\evidence\live-plugin-registry.json')
    Run-Test 'roundtrip' @('tests\scene_roundtrip.py')
    Run-Test 'native-light-persistence' @('tests\native_lighting_persistence.py')
    Run-Test 'mask-persistence' @('tests\studio_custom_masking_persistence.py')
    Run-Test 'timeline-persistence' @('tests\timeline_persistence.py')
    }
    }
    if($VerifyNavigationRestart -or $VerifyQuickAccessRestart){
        if($VerifyNavigationRestart){Run-Test 'gebo-camera-navigation' @('tests\gebo_camera_navigation.py','--restart-target',(Join-Path $game 'UserData\studio\StudioSceneNavigation.LastLoadedScene.data'))}
        if($VerifyQuickAccessRestart){
            Run-Test 'quickaccess-position-set' @('tests\quick_access_box_restart.py','set')
            # A force-killed process is not evidence of native OnDestroy persistence.
            Run-Test 'quickaccess-position-exit' @('tests\quick_access_box_restart.py','exit')
            if(!$p.WaitForExit(30000) -or $p.ExitCode -ne 0){throw 'QuickAccessBox first session did not exit normally through native confirmation'}
        }
        # Close only this runner's first process, preserve the private files and native tracking state for the second.
        Close-OwnedStudio $p
        $p=$null
        if(Get-NetTCPConnection -LocalPort 8765 -State Listen -ErrorAction SilentlyContinue){throw 'First Studio port still occupied'}
        $firstLog=Join-Path $game 'BepInEx\LogOutput.log'
        $firstUnity=Join-Path $game 'CharaStudio_Data\output_log.txt'
        $firstErrors=@(Get-Content $firstLog|Where-Object {$_ -match '\[Error|\[Fatal|MissingMethodException|TypeLoadException|Could not load'})
        $firstUnityErrors=@(Get-Content $firstUnity|Where-Object {$_ -match '(^|\s)(NullReferenceException|MissingReferenceException|IndexOutOfRangeException|ArgumentException|InvalidOperationException|TypeLoadException|MissingMethodException)(:|\s|$)'})
        Get-Content $firstLog|Where-Object {$_ -match 'Loading \[|Chainloader startup complete|KKStudioSocket|Studio Scene Navigation|Studio Scene Initial Camera|\[Error|\[Fatal|MissingMethodException|TypeLoadException|Could not load'}|Set-Content (Join-Path $evidence "$EvidencePrefix-session1-runtime.log") -Encoding UTF8
        $firstUnityErrors|Set-Content (Join-Path $evidence "$EvidencePrefix-session1-unity-exceptions.log") -Encoding UTF8
        if($firstErrors.Count -ne 0 -or $firstUnityErrors.Count -ne 0){throw "First session errors: $($firstErrors.Count)/$($firstUnityErrors.Count)"}
        Write-Host 'First session closed; BepInEx/Unity matched errors 0/0'
        $env:KKSTUDIOSOCKET_NAV_FIXTURE_DIR=$navFixtureDir
        $previousBetterSceneFixture=$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE
        if($env:KKSTUDIOSOCKET_VERIFY_BETTER_SCENE_FIXTURE -ceq '1'){$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE=$nativeFixtureDir}
        $env:KKSTUDIOSOCKET_FIXTURE_DIR=$fixtureDir
        try{if($ShowStartupDialog){$p=Start-Process -FilePath (Join-Path $game 'CharaStudio.exe') -ArgumentList '-show-screen-selector' -WorkingDirectory $game -PassThru}else{$p=Start-Process -FilePath (Join-Path $game 'CharaStudio.exe') -WorkingDirectory $game -PassThru}}finally{$env:KKSTUDIOSOCKET_FIXTURE_DIR=$previousFixtureDir;$env:KKSTUDIOSOCKET_NAV_FIXTURE_DIR=$previousNavFixtureDir;$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE=$previousBetterSceneFixture}
        $script:runnerStudioIds+=@($p.Id)
        $p.Id|Set-Content bin\agent-studio.pid
        Run-Test 'restart-smoke' @('tests\smoke.py') $p
        if($VerifyNavigationRestart){Run-Test 'gebo-navigation-restart' @('tests\gebo_navigation_restart.py',(Split-Path -Leaf $navFixtureDir))}
        if($VerifyQuickAccessRestart){Run-Test 'quickaccess-position-restart' @('tests\quick_access_box_restart.py','observe',(Join-Path $evidence "$EvidencePrefix-quickaccess-position-set.jsonl"),(Join-Path $game 'BepInEx\config\KK_QuickAccessBox.cfg'))}
    }elseif(-not $FocusSceneSettings -and -not $FocusAddonLite -and -not $FocusTimeline -and -not $FocusRenderer -and -not $FocusLifetime -and -not $FocusProjectorCatalog -and -not $FocusNodes -and -not $FocusQuickAccess -and -not $FocusConfig){
        Run-Test 'gebo-camera-navigation' @('tests\gebo_camera_navigation.py')
    }
}
}catch{
    # Continue into normal final verification only for the exact test failure
    # observed after its process exited. Cleanup exceptions still propagate.
    if($null -eq $script:knownTestFailure -or $_.Exception.Message -cne $script:knownTestFailure.message){throw}
}finally{
    Close-OwnedStudio $p
    $p=$null
    $log=Join-Path $game 'BepInEx\LogOutput.log'
    if(Test-Path -LiteralPath $log){
        Get-Content -LiteralPath $log|Where-Object {$_ -match 'Loading \[|Chainloader startup complete|KKStudioSocket|\[Error|\[Fatal|MissingMethodException|TypeLoadException|Could not load'}|
            Set-Content (Join-Path $evidence "$EvidencePrefix-runtime.log") -Encoding UTF8
    }
    if(Get-LiveGameProcesses){throw "A game process is still open; preserve backup at $backup, do not restore concurrently"}
    if(Get-NetTCPConnection -LocalPort 8765 -State Listen -ErrorAction SilentlyContinue){throw "Port still listening; preserve backup at $backup"}
    $unityLog=Join-Path $game 'CharaStudio_Data\output_log.txt'
    if(Test-Path -LiteralPath $unityLog){
        Get-Content -LiteralPath $unityLog | Where-Object {$_ -match '(^|\s)(NullReferenceException|MissingReferenceException|IndexOutOfRangeException|ArgumentException|InvalidOperationException|TypeLoadException|MissingMethodException)(:|\s|$)'} | Set-Content (Join-Path $evidence "$EvidencePrefix-unity-exceptions.log") -Encoding UTF8
    }
    $restored=@(foreach($row in $rows){
        if($row.Present){
            Copy-Item -LiteralPath $row.Backup -Destination $row.Path -Force
            if((Get-FileHash -LiteralPath $row.Path).Hash -ne $row.SHA256){throw "Restore hash mismatch: $($row.Path)"}
        }elseif(Test-Path -LiteralPath $row.Path){Remove-Item -LiteralPath $row.Path -Force}
        [pscustomobject]@{Path=$row.Path;OriginallyPresent=$row.Present;OriginalSHA256=$row.SHA256;Restored=$true}
    })
    $restored|Export-Csv (Join-Path $evidence "$EvidencePrefix-cache-restoration.csv") -NoTypeInformation -Encoding UTF8
    # Native test removes only its own verified files. Never delete an unexpected artifact.
    if($nativeFixtureDir -and (Test-Path -LiteralPath $nativeFixtureDir)){
        $nativeDir=Get-Item -LiteralPath $nativeFixtureDir
        if($nativeDir.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Native fixture directory became a reparse point'}
        if(@(Get-ChildItem -LiteralPath $nativeFixtureDir -Force).Count){throw 'Native fixture directory not empty; preserving for inspection'}
        Remove-Item -LiteralPath $nativeFixtureDir
    }
    # Remove only the runner-owned generated fixture PNGs, never arbitrary user files.
    if(Test-Path -LiteralPath $navFixtureDir){
        $dir=Get-Item -LiteralPath $navFixtureDir
        if($dir.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Navigation fixture directory became a reparse point'}
        $files=@(Get-ChildItem -LiteralPath $navFixtureDir -Force)
        if(@($files|Where-Object {$_.PSIsContainer -or $_.Attributes -band [IO.FileAttributes]::ReparsePoint -or $_.Name -notmatch '^fixture-(0[0-9]|1[0-2])\.png$'}).Count){
            throw 'Unexpected navigation fixture entries; preserving for inspection'
        }
        # Each generated scene must match a hash of one of this process's private native snapshots.
        $hashes=@(Get-ChildItem -LiteralPath $fixtureDir -File -Filter '*.png'|ForEach-Object {(Get-FileHash -LiteralPath $_.FullName).Hash})
        foreach($f in $files){if((Get-FileHash -LiteralPath $f.FullName).Hash -notin $hashes){throw "Navigation fixture changed: $($f.Name)"}}
        foreach($f in $files){Remove-Item -LiteralPath $f.FullName -Force}
        Remove-Item -LiteralPath $navFixtureDir
    }
    if($audioEnabled){
        if($audioFixture){
            if(!$audioHash -or !(Test-Path -LiteralPath $audioFixture) -or (Get-FileHash -LiteralPath $audioFixture).Hash -cne $audioHash){throw 'Owned audio fixture changed; preserving for inspection'}
            Remove-Item -LiteralPath $audioFixture
        }
        $audioAfter=Audio-Manifest
        if(($audioBefore -join '|') -cne ($audioAfter -join '|')){throw 'User audio manifest changed unexpectedly'}
        $env:KKSTUDIOSOCKET_AUDIO_FIXTURE_NAME=$previousAudioName
        Write-Host "Unchanged user WAV hashes: $($audioAfter.Count)"
    }
    foreach($record in $mediaFixtures){
        if(!(Test-Path -LiteralPath $record.Path)){throw 'Owned media fixture disappeared unexpectedly'}
        if($record.Hash -and (Get-FileHash -LiteralPath $record.Path).Hash -ne $record.Hash){throw 'Owned media fixture changed; preserving for inspection'}
        Remove-Item -LiteralPath $record.Path
    }
    if($cardEnabled){
        foreach($sex in @('male','female')){
            foreach($slot in 0,1){
                $name=$cardFixtureId+'_'+$sex+'_'+$slot+'.png'
                $src=Join-Path $fixtureDir $name
                $dest=Join-Path (Join-Path $game ('UserData\chara\'+$sex)) $name
                if(Test-Path -LiteralPath $dest){
                    if(!(Test-Path -LiteralPath $src) -or (Get-FileHash -LiteralPath $src).Hash -ne (Get-FileHash -LiteralPath $dest).Hash){throw 'Owned character fixture changed; preserving'}
                    Remove-Item -LiteralPath $dest
                }
            }
        }
        $cardAfter=Card-Manifest
        if(($cardBefore -join '|') -cne ($cardAfter -join '|')){throw 'User character card manifest changed unexpectedly'}
        Write-Host "Unchanged user card hashes: $($cardAfter.Count)"
    }
    $env:KKSTUDIOSOCKET_CARD_FIXTURE_ID=$previousCardId
    $mediaAfter=Media-Manifest
    if(($mediaBefore -join '|') -cne ($mediaAfter -join '|')){throw 'User background/frame file manifest changed unexpectedly'}
    Write-Host "Unchanged user media hashes: $($mediaAfter.Count)"
    $sceneAfter=User-SceneManifest
    $sceneAfter|Set-Content (Join-Path $backup 'user-scenes-after.txt') -Encoding UTF8
    if(($sceneBefore -join '|') -cne ($sceneAfter -join '|')){throw 'User scene file manifest changed unexpectedly; inspect manifests'}
    Write-Host "Unchanged user scene hashes: $($sceneAfter.Count)"
    Write-Host "Restored $($restored.Count) exact preference/cache file states; backup: $backup"
    if($null -ne $screenBefore){
        $screenAfter=@(Get-NodesScreenPreferences)
        if(($screenBefore|ConvertTo-Json -Compress) -cne ($screenAfter|ConvertTo-Json -Compress)){
            $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\illusion\Koikatu\CharaStudio',$true)
            if(!$key){throw 'Cannot open native Screenmanager preferences for restoration'}
            try{
                foreach($name in @($key.GetValueNames()|Where-Object {$_ -like 'Screenmanager *'})){
                    if($name -cnotin @($screenBefore.Name)){$key.DeleteValue($name,$false)}
                }
                foreach($row in $screenBefore){$key.SetValue($row.Name,[int]$row.Value,[Microsoft.Win32.RegistryValueKind]::DWord)}
            }finally{$key.Close()}
            $screenAfter=@(Get-NodesScreenPreferences)
        }
        if(($screenBefore|ConvertTo-Json -Compress) -cne ($screenAfter|ConvertTo-Json -Compress)){throw 'Screenmanager exact restoration mismatch'}
        [pscustomobject]@{before=$screenBefore;after=$screenAfter;restored=$true}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $evidence "$EvidencePrefix-screen-restoration.json") -Encoding UTF8
        Write-Host "Restored $($screenBefore.Count) exact native Screenmanager values"
    }
}
$studioRunning=[bool](Get-LiveGameProcesses)
$portListening=[bool](Get-NetTCPConnection -LocalPort 8765 -State Listen -ErrorAction SilentlyContinue)
$matchedErrors=@(Get-Content (Join-Path $evidence "$EvidencePrefix-runtime.log")|Where-Object {$_ -match '\[Error|\[Fatal|MissingMethodException|TypeLoadException|Could not load'}).Count
$unityErrors=@(Get-Content (Join-Path $evidence "$EvidencePrefix-unity-exceptions.log") -ErrorAction SilentlyContinue).Count
'Studio running: '+$studioRunning
'Port listening: '+$portListening
'Matched errors: '+$matchedErrors
'Unity matched exceptions: '+$unityErrors
if($studioRunning -or $portListening -or $matchedErrors -ne 0 -or $unityErrors -ne 0){
    throw 'Regression failed runtime diagnostics or process cleanup'
}
    if($null -ne $script:knownTestFailure){
        # All test processes returned from WaitForExit; Studio cleanup and exact
        # manifest restoration above succeeded. Independently fail closed if
        # any owned runtime process or direct descendant is still visible.
        $owned=@($script:runnerTestIds)+@($script:runnerStudioIds)
        # Windows can retain process records briefly after WaitForExit. Allow a
        # bounded drain, but never discard a still-live or ambiguous identity.
        $drain=[Diagnostics.Stopwatch]::StartNew()
        do {
            $inventory=@(Get-CimInstance Win32_Process -ErrorAction Stop)
            $live=@(Get-StudioRuntimeProcessBlockers -Inventory $inventory -RunnerId $PID -OwnedIds $owned -ConsoleHostPath (Join-Path $env:SystemRoot 'System32\conhost.exe'))
            if(!$live.Count){break}
            if($drain.Elapsed.TotalSeconds -ge 10){break}
            Start-Sleep -Milliseconds 250
        } while($true)
        if($live.Count){
            $live|Select-Object ProcessId,ParentProcessId,Name|ConvertTo-Json|Write-Host
            throw 'Owned process/child still visible after test failure; preserve FIFO owner'
        }
        if($restored.Count -ne $rows.Count -or @($restored|Where-Object {-not $_.Restored}).Count){throw 'Exact restoration evidence incomplete'}
        $failureFile=Join-Path $evidence "$EvidencePrefix-terminal-test-failure.json"
        [pscustomobject]@{
            session=$EvidencePrefix;outcome='verified-terminal-test-failure';test=$script:knownTestFailure
            ownedTestCount=$script:runnerTestIds.Count;ownedStudioCount=$script:runnerStudioIds.Count
            matchingLiveProcesses=$live.Count;portListening=$portListening;restorationRows=$restored.Count
            cardHashes=$(if($cardEnabled){$cardAfter.Count}else{$null});mediaHashes=$mediaAfter.Count;sceneHashes=$sceneAfter.Count
            matchedErrors=$matchedErrors;unityErrors=$unityErrors
        }|ConvertTo-Json -Depth 5|Set-Content -LiteralPath $failureFile -Encoding UTF8
        Exit-StudioRuntimeQueue $queueDirectory $queueOwner ('docs/evidence/'+$EvidencePrefix+'-terminal-test-failure.json; exact cleanup and diagnostics verified') -Outcome verified-terminal-test-failure
        $queueReleased=$true
        Write-Host "Studio FIFO released after verified terminal test failure: $EvidencePrefix"
        throw $script:knownTestFailure.message
    }
    Exit-StudioRuntimeQueue $queueDirectory $queueOwner ('docs/evidence/'+$EvidencePrefix+'-cache-restoration.csv; verified process/port cleanup and diagnostics')
    $queueReleased=$true
    Write-Host "Studio FIFO released: $EvidencePrefix"
}catch{
    # Keep durable ownership for any ambiguous, interrupted or unclean run.
    if(-not $queueReleased){
        Write-Warning "Studio FIFO owner retained for $EvidencePrefix; do not clear automatically. Inspect runner evidence and process identity."
    }
    throw
}
