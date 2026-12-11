# Shared FIFO for the Studio test runtime. Windows PowerShell 5.1 compatible.
# The exclusive file handle serializes state transitions; the durable owner survives crashes.
function Invoke-StudioQueueTransaction {
    param([string]$Directory,[scriptblock]$Action)
    # Resolve through PowerShell's filesystem provider before using .NET I/O.
    # Set-Location does not necessarily change the .NET process working directory.
    $Directory=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Directory)
    [void][IO.Directory]::CreateDirectory($Directory)
    $gatePath=Join-Path $Directory 'gate.lock'
    $statePath=Join-Path $Directory 'state.json'
    $watch=[Diagnostics.Stopwatch]::StartNew()
    $gate=$null
    while($null -eq $gate){
        try{$gate=[IO.File]::Open($gatePath,[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)}
        catch [IO.IOException]{if($watch.Elapsed.TotalSeconds -ge 15){throw 'Studio queue gate busy; no state changed'};Start-Sleep -Milliseconds 100}
    }
    try{
        if([IO.File]::Exists($statePath)){
            $state=Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
            if($state.version -ne 1 -or $null -eq $state.PSObject.Properties['owner'] -or $null -eq $state.PSObject.Properties['pending'] -or $null -eq $state.PSObject.Properties['history']){throw 'Invalid Studio queue state; fail closed'}
        }else{
            $state=[pscustomobject]@{version=1;owner=$null;pending=@();history=@()}
        }
        $result=& $Action $state
        $temp=Join-Path $Directory ([guid]::NewGuid().ToString('N')+'.tmp')
        try{
            [IO.File]::WriteAllText($temp,($state|ConvertTo-Json -Depth 8),[Text.UTF8Encoding]::new($false))
            if([IO.File]::Exists($statePath)){[IO.File]::Replace($temp,$statePath,($temp+'.previous'));[IO.File]::Delete($temp+'.previous')}
            else{[IO.File]::Move($temp,$statePath)}
        }finally{if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}}
        return $result
    }finally{$gate.Dispose()}
}

function Enter-StudioRuntimeQueue {
    param([string]$Directory,[string]$Session,[ValidateRange(1,86400)][int]$WaitSeconds=900)
    $identity=[pscustomobject]@{
        ticket=[guid]::NewGuid().ToString('N');session=$Session;pid=$PID
        processStartTicks=(Get-Process -Id $PID).StartTime.ToUniversalTime().Ticks.ToString()
        enqueuedUtc=[DateTime]::UtcNow.ToString('o')
    }
    Invoke-StudioQueueTransaction $Directory {
        param($state)
        $state.pending=@($state.pending|Where-Object {$null -ne $_})+@($identity)
    }
    $watch=[Diagnostics.Stopwatch]::StartNew()
    while($true){
        $acquired=Invoke-StudioQueueTransaction $Directory {
            param($state)
            $pending=@($state.pending|Where-Object {$null -ne $_})
            if($null -eq $state.owner -and $pending.Count -gt 0 -and $pending[0].ticket -ceq $identity.ticket){
                $state.owner=$identity
                $state.pending=@($pending|Where-Object {$_.ticket -cne $identity.ticket})
                return $true
            }
            return $false
        }
        if($acquired){return $identity}
        if($watch.Elapsed.TotalSeconds -ge $WaitSeconds){
            Invoke-StudioQueueTransaction $Directory {
                param($state)
                # Cancel only this caller's unacquired ticket. Never remove another owner.
                $state.pending=@($state.pending|Where-Object {$null -ne $_ -and $_.ticket -cne $identity.ticket})
                $state.history=@($state.history|Where-Object {$null -ne $_})+@([pscustomobject]@{ticket=$identity.ticket;session=$Session;outcome='queue-timeout';utc=[DateTime]::UtcNow.ToString('o')})
            }
            throw 'Studio queue wait expired; owner and other tickets preserved'
        }
        Start-Sleep -Milliseconds 250
    }
}

function Exit-StudioRuntimeQueue {
    param([string]$Directory,$Identity,[string]$Evidence,[ValidateSet('verified-terminal','verified-terminal-test-failure')][string]$Outcome='verified-terminal')
    if([string]::IsNullOrWhiteSpace($Evidence)){throw 'Terminal evidence is required to release Studio runtime'}
    Invoke-StudioQueueTransaction $Directory {
        param($state)
        $currentTicks=(Get-Process -Id $PID).StartTime.ToUniversalTime().Ticks.ToString()
        if($null -eq $state.owner -or $state.owner.ticket -cne $Identity.ticket -or $state.owner.pid -ne $PID -or $state.owner.processStartTicks -cne $currentTicks){throw 'Studio queue owner identity mismatch; lock preserved'}
        $state.history=@($state.history|Where-Object {$null -ne $_})+@([pscustomobject]@{ticket=$Identity.ticket;session=$Identity.session;outcome=$Outcome;evidence=$Evidence;utc=[DateTime]::UtcNow.ToString('o')})
        $state.owner=$null
    }
}

# The runner's own Windows console host remains alive until the runner exits.
# Ignore only its exact system executable, with no descendants or test ownership.
function Get-StudioRuntimeProcessBlockers {
    param([object[]]$Inventory,[int]$RunnerId,[int[]]$OwnedIds,[string]$ConsoleHostPath)
    $tracked=@($RunnerId)+@($OwnedIds)
    do {
        $previous=$tracked.Count
        $tracked=@($tracked+@($Inventory|Where-Object {$_.ParentProcessId -in $tracked}|ForEach-Object {[int]$_.ProcessId})|Sort-Object -Unique)
    } while($tracked.Count -ne $previous)
    foreach($entry in @($Inventory|Where-Object {$_.ProcessId -in $tracked -and $_.ProcessId -ne $RunnerId})){
        $runnerConsole=$entry.ProcessId -notin $OwnedIds -and $entry.ParentProcessId -eq $RunnerId -and
            $entry.Name -ieq 'conhost.exe' -and $entry.ExecutablePath -and $entry.ExecutablePath -ieq $ConsoleHostPath -and
            -not @($Inventory|Where-Object {$_.ParentProcessId -eq $entry.ProcessId}).Count
        if(-not $runnerConsole){$entry}
    }
}
function Assert-StudioRuntimeRecoveryEvidence {
    param(
        [object]$Owner,
        [string]$Session,
        [int]$OwnerPid,
        [string]$OwnerProcessStartTicks,
        [string]$CurrentProcessStartTicks,
        [bool]$StudioRunning,
        [bool]$PortListening,
        [int]$ActiveRunnerCount,
        [string]$EvidenceText,
        [object[]]$RestorationRows
    )
    if($null -eq $Owner -or $Owner.session -cne $Session -or $Owner.pid -ne $OwnerPid -or
        $Owner.processStartTicks -cne $OwnerProcessStartTicks){throw 'Stale Studio queue owner identity mismatch'}
    if($CurrentProcessStartTicks -ceq $OwnerProcessStartTicks){throw 'Studio queue owner process is still alive'}
    if($StudioRunning -or $PortListening -or $ActiveRunnerCount -gt 0){throw 'Studio runtime or test runner is still active'}
    foreach($marker in @('Studio running: False','Port listening: False','Matched errors:','Unity matched exceptions:')){
        if($EvidenceText.IndexOf($marker,[StringComparison]::OrdinalIgnoreCase) -lt 0){
            throw "Terminal runner evidence is missing $marker"
        }
    }
    if($EvidenceText -notmatch 'Restored \d+ exact preference/cache file states; backup:'){
        throw 'Terminal runner evidence does not confirm exact cache restoration'
    }
    if($null -eq $RestorationRows -or $RestorationRows.Count -lt 1){throw 'Restoration evidence is empty'}
    foreach($row in $RestorationRows){
        if([string]::IsNullOrWhiteSpace([string]$row.Path) -or [string]::IsNullOrWhiteSpace([string]$row.Restored) -or
            [string]$row.Restored -cne 'True'){throw 'A restoration row is incomplete or not marked restored'}
        $exists=Test-Path -LiteralPath $row.Path
        $originallyPresent=[Convert]::ToBoolean($row.OriginallyPresent)
        if($exists -ne $originallyPresent){throw "Restored file existence differs from original state: $($row.Path)"}
        if($originallyPresent){
            if([string]$row.OriginalSHA256 -notmatch '^[0-9a-fA-F]{64}$'){throw "Original SHA256 is invalid: $($row.Path)"}
            $actual=(Get-FileHash -LiteralPath $row.Path -Algorithm SHA256 -ErrorAction Stop).Hash
            if($actual -ine [string]$row.OriginalSHA256){throw "Restored file hash differs from original: $($row.Path)"}
        }
    }
    return $true
}

function Repair-StudioRuntimeQueue {
    param(
        [string]$Directory,
        [string]$Session,
        [int]$OwnerPid,
        [string]$OwnerProcessStartTicks,
        [string]$Evidence,
        [string]$RestorationCsv
    )
    foreach($path in @($Evidence,$RestorationCsv)){
        if([string]::IsNullOrWhiteSpace($path) -or -not (Test-Path -LiteralPath $path -PathType Leaf)){
            throw "Required terminal recovery evidence is missing: $path"
        }
    }
    $evidencePath=(Resolve-Path -LiteralPath $Evidence).Path
    $restorationPath=(Resolve-Path -LiteralPath $RestorationCsv).Path
    $evidenceText=[IO.File]::ReadAllText($evidencePath)
    $rows=@(Import-Csv -LiteralPath $restorationPath -ErrorAction Stop)
    $process=Get-Process -Id $OwnerPid -ErrorAction SilentlyContinue
    $currentTicks=if($null -ne $process){$process.StartTime.ToUniversalTime().Ticks.ToString()}else{''}
    $studioRunning=@(Get-Process -Name CharaStudio -ErrorAction SilentlyContinue).Count -gt 0
    $netstat=& (Join-Path $env:SystemRoot 'System32\netstat.exe') -ano -p tcp 2>&1
    if($LASTEXITCODE -ne 0){throw 'Unable to inspect TCP listener state; stale owner recovery refused'}
    $portListening=@($netstat|Where-Object {$_ -match '^\s*TCP\s+\S+:8765\s+\S+\s+LISTENING\b'}).Count -gt 0
    $inventory=@(Get-CimInstance Win32_Process -ErrorAction Stop)
    $activeRunners=@($inventory|Where-Object {
        $_.CommandLine -match '(?i)(Invoke-UiRegression\.ps1|native_character_status\.py)'
    })
    $pidReused=($currentTicks -and $currentTicks -cne $OwnerProcessStartTicks)
    Invoke-StudioQueueTransaction $Directory {
        param($state)
        if(@($state.pending|Where-Object {$null -ne $_}).Count -ne 0){throw 'Pending Studio queue tickets prevent stale-owner recovery'}
        Assert-StudioRuntimeRecoveryEvidence -Owner $state.owner -Session $Session -OwnerPid $OwnerPid -OwnerProcessStartTicks $OwnerProcessStartTicks -CurrentProcessStartTicks $currentTicks -StudioRunning $studioRunning -PortListening $portListening -ActiveRunnerCount $activeRunners.Count -EvidenceText $evidenceText -RestorationRows $rows|Out-Null
        $state.history=@($state.history|Where-Object {$null -ne $_})+@([pscustomobject]@{
            ticket=$state.owner.ticket;session=$Session;outcome='verified-stale-owner-recovered'
            evidence=($evidencePath+'; '+$restorationPath)
            ownerPid=$OwnerPid;ownerProcessStartTicks=$OwnerProcessStartTicks
            currentPidReused=[bool]$pidReused;utc=[DateTime]::UtcNow.ToString('o')
        })
        $state.owner=$null
        return [pscustomobject]@{session=$Session;ownerPid=$OwnerPid;ownerPidReused=[bool]$pidReused;restorationRows=$rows.Count}
    }
}
