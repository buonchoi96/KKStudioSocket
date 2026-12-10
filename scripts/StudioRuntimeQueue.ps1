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
