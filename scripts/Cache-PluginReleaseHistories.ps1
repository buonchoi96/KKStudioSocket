param(
    [string]$StatusPath,
    [string]$CacheDirectory,
    [ValidateRange(1,60)][int]$MaxRequests = 30,
    [string[]]$Repository,
    [switch]$IncludeKnown,
    [ValidateRange(0,720)][int]$MaxCacheAgeHours = 24,
    [switch]$PlanOnly
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $StatusPath) { $StatusPath = Join-Path $root 'docs\plugin-family-status.csv' }
if (-not $CacheDirectory) { $CacheDirectory = Join-Path $root 'docs\evidence\release-histories' }
$rows = @(Import-Csv -LiteralPath $StatusPath | Where-Object {
    ($IncludeKnown -or $_.ReleaseStatus -match 'LOOKUP') -and
    $_.SourceRepo -match '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$' -and
    (!$Repository -or $_.SourceRepo -in $Repository)
})
$queue = @(foreach ($group in $rows | Group-Object SourceRepo) {
    [pscustomobject]@{
        Repo=$group.Name
        LiveAssemblies=@($group.Group | Where-Object {[int]$_.LiveCount -gt 0}).Count
        Assemblies=$group.Count
    }
})
if ($Repository) {
    $unknown = @($Repository | Where-Object { $_ -notin $queue.Repo })
    if ($unknown.Count) { throw ('Requested repositories absent from eligible inventory: ' + ($unknown -join ', ')) }
}
$queue = @($queue | Sort-Object @{Expression='LiveAssemblies';Descending=$true},@{Expression='Assemblies';Descending=$true},Repo)
$queue | Format-Table -AutoSize
if ($PlanOnly) { Write-Host "Planned repositories: $($queue.Count); no network calls."; return }
New-Item -ItemType Directory -Path $CacheDirectory -Force | Out-Null
$headers = @{'User-Agent'='KKStudioSocket-maintenance';'Accept'='application/vnd.github+json'}
$rate = Invoke-RestMethod -Uri 'https://api.github.com/rate_limit' -Headers $headers -TimeoutSec 10
if ([int]$rate.resources.core.remaining -lt 2) {
    Write-Host ('REST budget exhausted. Reset UTC: '+[DateTimeOffset]::FromUnixTimeSeconds($rate.resources.core.reset).ToString('o'))
    return
}
$budget = [Math]::Min($MaxRequests,[int]$rate.resources.core.remaining-1)
foreach ($entry in $queue) {
    $file = Join-Path $CacheDirectory ($entry.Repo.Replace('/','__')+'.json')
    if (Test-Path -LiteralPath $file) {
        $cached = Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($cached.Complete -and ([DateTime]::UtcNow-[DateTime]::Parse($cached.FetchedUtc).ToUniversalTime()).TotalHours -lt $MaxCacheAgeHours) { continue }
    }
    if ($budget -le 0) { Write-Host 'Bounded request budget exhausted.'; break }
    $releases = New-Object 'System.Collections.Generic.List[object]'
    $complete = $false
    $page = 1
    $url = "https://api.github.com/repos/$($entry.Repo)/releases?per_page=100&page=$page"
    while ($budget -gt 0) {
        $budget--
        try {
            $response = Invoke-WebRequest -UseBasicParsing -Uri $url -Headers $headers -TimeoutSec 25
            $decoded = $response.Content | ConvertFrom-Json
            $batch = @($decoded | Where-Object { $null -ne $_ })
            foreach ($r in $batch) {
                if ($r.draft -or $r.prerelease) { continue }
                $releases.Add([pscustomobject]@{
                    Tag=$r.tag_name;Published=$r.published_at;Url=$r.html_url
                    Assets=@($r.assets | Select-Object name,size,browser_download_url,digest)
                })
            }
            if ($batch.Count -lt 100) { $complete = $true; break }
            if ($response.Headers['X-RateLimit-Remaining'] -and [int]$response.Headers['X-RateLimit-Remaining'] -lt 2) { $budget=0; break }
            $page++
            $url = "https://api.github.com/repos/$($entry.Repo)/releases?per_page=100&page=$page"
        } catch {
            $status = if ($_.Exception.Response) {[int]$_.Exception.Response.StatusCode} else {0}
            Write-Warning "$($entry.Repo): HTTP $status $($_.Exception.Message)"
            if ($status -in 403,429 -or $status -eq 0) { $budget = 0 }
            break
        }
    }
    # Persist partial results as partial, never overwrite a complete cache with an incomplete history.
    $record = [pscustomobject]@{Repo=$entry.Repo;FetchedUtc=[DateTime]::UtcNow.ToString('o');Complete=$complete;Releases=@($releases.ToArray())}
    $destination = if (!$complete -and (Test-Path -LiteralPath $file)) { $file+'.partial.json' } else { $file }
    $tmp = $destination+'.tmp'
    $record | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $tmp -Encoding UTF8
    Move-Item -LiteralPath $tmp -Destination $destination -Force
    Write-Host "$($entry.Repo): $($releases.Count) stable releases; complete=$complete; remaining budget=$budget"
}
