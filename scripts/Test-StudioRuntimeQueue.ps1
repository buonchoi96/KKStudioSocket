param([string]$EvidencePath)
$ErrorActionPreference='Stop'
$helper=Join-Path $PSScriptRoot 'StudioRuntimeQueue.ps1'
. $helper
$dir=Join-Path ([IO.Path]::GetTempPath()) ('kkstudio-queue-test-'+[guid]::NewGuid().ToString('N'))
$jobs=@()
$events=@()
function Assert-Queue($condition,[string]$name){
    if(-not $condition){throw "FAIL $name"}
    $script:events+=@([pscustomobject]@{test=$name;status='PASS'})
    Write-Host "PASS $name"
}
function Read-State { Invoke-StudioQueueTransaction $dir { param($state) return $state } }
function Wait-Pending([string]$session){
    $sw=[Diagnostics.Stopwatch]::StartNew()
    while($sw.Elapsed.TotalSeconds -lt 15){
        if(@((Read-State).pending|Where-Object {$_.session -eq $session}).Count -eq 1){return}
        Start-Sleep -Milliseconds 100
    }
    foreach($j in $jobs){Write-Host "Worker $($j.Id) $($j.State)";Receive-Job $j -Keep -ErrorAction Continue}; throw "Pending ticket not observed for $session"
}
try{
    $owner=Enter-StudioRuntimeQueue $dir 'A' 2
    Assert-Queue ((Read-State).owner.ticket -ceq $owner.ticket) 'persistent-owner'
    Push-Location (Split-Path -Parent $dir)
    try {
        $relative=Invoke-StudioQueueTransaction (Split-Path -Leaf $dir) {param($state) return $state.owner.ticket}
        Assert-Queue ($relative -ceq $owner.ticket) 'relative-path-resolves-same-owner'
    } finally {Pop-Location}
    foreach($name in @('B','C')){
        $jobs+=Start-Job -ArgumentList $helper,$dir,$name -ScriptBlock {
            param($helper,$dir,$name)
            $ErrorActionPreference='Stop'; . $helper
            $id=Enter-StudioRuntimeQueue $dir $name 30
            Start-Sleep -Milliseconds 300
            Exit-StudioRuntimeQueue $dir $id ('synthetic-'+$name)
        }
        Wait-Pending $name
    }
    Assert-Queue (((Read-State).pending.session -join ',') -ceq 'B,C') 'fifo-enqueue-order'
    $wrong=[pscustomobject]@{ticket='not-owner';session='wrong'}
    $rejected=$false
    try{Exit-StudioRuntimeQueue $dir $wrong 'synthetic'}catch{$rejected=$true}
    Assert-Queue ($rejected -and (Read-State).owner.ticket -ceq $owner.ticket) 'wrong-ticket-rejected'
    $timedOut=$false
    try{Enter-StudioRuntimeQueue $dir 'timeout' 1|Out-Null}catch{$timedOut=$_.Exception.Message -match 'wait expired'}
    Assert-Queue ($timedOut -and ((Read-State).pending.session -join ',') -ceq 'B,C') 'timeout-only-removes-own-ticket'
    Assert-Queue ((Read-State).owner.ticket -ceq $owner.ticket) 'owner-retained-during-wait'
    Exit-StudioRuntimeQueue $dir $owner 'synthetic-A'
    $jobs|Wait-Job -Timeout 40|Out-Null
    foreach($j in $jobs){if($j.State -ne 'Completed'){throw "Worker failed: $($j.State)"};Receive-Job $j -ErrorAction Stop}
    $state=Read-State
    Assert-Queue ((@($state.history|Where-Object {$_.outcome -eq 'verified-terminal'}).session -join ',') -ceq 'A,B,C') 'fifo-terminal-order'
    Assert-Queue ($null -eq $state.owner -and @($state.pending).Count -eq 0) 'queue-empty-after-release'
    $failed=Enter-StudioRuntimeQueue $dir 'terminal-test-failure' 2
    Exit-StudioRuntimeQueue $dir $failed 'synthetic-confirmed-cleanup' -Outcome verified-terminal-test-failure
    $state=Read-State
    Assert-Queue ($null -eq $state.owner -and $state.history[-1].outcome -ceq 'verified-terminal-test-failure') 'terminal-test-failure-is-not-pass'
    $crash=Start-Job -ArgumentList $helper,$dir -ScriptBlock {
        param($helper,$dir);$ErrorActionPreference='Stop';. $helper
        Enter-StudioRuntimeQueue $dir 'abandoned-owner' 2|Out-Null
        # Exit without release, simulating runner termination before terminal evidence.
    }
    $jobs+=@($crash)
    $crash|Wait-Job -Timeout 15|Out-Null
    if($crash.State -ne 'Completed'){throw 'Abandonment simulation did not complete'}
    Receive-Job $crash -ErrorAction Stop
    $abandoned=(Read-State).owner
    $timedOut=$false
    try{Enter-StudioRuntimeQueue $dir 'after-abandonment' 1|Out-Null}catch{$timedOut=$_.Exception.Message -match 'wait expired'}
    Assert-Queue ($timedOut -and (Read-State).owner.ticket -ceq $abandoned.ticket) 'abandoned-owner-fails-closed'
    $consolePath=Join-Path $env:SystemRoot 'System32\conhost.exe'
    $console=[pscustomobject]@{ProcessId=20;ParentProcessId=10;Name='conhost.exe';ExecutablePath=$consolePath}
    $owned=[pscustomobject]@{ProcessId=30;ParentProcessId=10;Name='python.exe';ExecutablePath='python.exe'}
    $descendant=[pscustomobject]@{ProcessId=40;ParentProcessId=30;Name='worker.exe';ExecutablePath='worker.exe'}
    Assert-Queue (@(Get-StudioRuntimeProcessBlockers @($console) 10 @(30) $consolePath).Count -eq 0) 'runner-system-console-not-test-child'
    Assert-Queue ((@(Get-StudioRuntimeProcessBlockers @($console,$owned,$descendant) 10 @(30) $consolePath).ProcessId -join ',') -ceq '30,40') 'owned-test-and-descendant-block'
    $fake=[pscustomobject]@{ProcessId=20;ParentProcessId=10;Name='conhost.exe';ExecutablePath='C:\other\conhost.exe'}
    Assert-Queue (@(Get-StudioRuntimeProcessBlockers @($fake) 10 @(30) $consolePath).Count -eq 1) 'unverified-console-path-blocks'
    $consoleChild=[pscustomobject]@{ProcessId=21;ParentProcessId=20;Name='worker.exe';ExecutablePath='worker.exe'}
    Assert-Queue (@(Get-StudioRuntimeProcessBlockers @($console,$consoleChild) 10 @(30) $consolePath).Count -eq 2) 'console-with-descendant-blocks'
    Assert-Queue (@(Get-StudioRuntimeProcessBlockers @($console) 10 @(20) $consolePath).Count -eq 1) 'tracked-console-blocks'
    if($EvidencePath){$events|ConvertTo-Json -Depth 4|Set-Content -LiteralPath $EvidencePath -Encoding UTF8}
}finally{
    foreach($j in $jobs){Remove-Job $j -Force -ErrorAction SilentlyContinue}
    if(Test-Path -LiteralPath $dir){Remove-Item -LiteralPath $dir -Recurse -Force}
}
