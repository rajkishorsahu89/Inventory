<#
.SYNOPSIS
    Syncs ActivityWatch AFK events to the ERP activity dashboard.

.DESCRIPTION
    Reads the last N hours of AFK events from the local ActivityWatch server
    (http://localhost:5600) and POSTs them to the ERP endpoint.

    Setup:
      1. Install ActivityWatch from https://activitywatch.net
      2. Edit the three variables below (ERP_URL, EMAIL, PASSWORD)
      3. Run once manually to verify, then schedule via Task Scheduler:
           Action: powershell.exe
           Args:   -NonInteractive -File "C:\path\to\aw-sync.ps1"
           Trigger: Every 30 minutes

.NOTES
    Requires ActivityWatch running on localhost:5600.
    AFK data comes from the bucket named "aw-watcher-afk_<hostname>".
#>

# ── Configuration ─────────────────────────────────────────────────────────────
$ERP_URL  = "https://your-erp.example.com"   # No trailing slash
$EMAIL    = "you@company.com"
$PASSWORD = "yourpassword"
$AW_URL   = "http://localhost:5600"
$HOURS    = 25    # how many hours back to pull (overlap is safe — server merges by max)
# ──────────────────────────────────────────────────────────────────────────────

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Write-Log($msg) {
    Write-Host "$(Get-Date -Format 'HH:mm:ss') $msg"
}

# 1. Login to ERP and get JWT
Write-Log "Logging in to ERP..."
$loginBody = @{ email = $EMAIL; password = $PASSWORD } | ConvertTo-Json
$loginResp = Invoke-RestMethod -Method Post `
    -Uri "$ERP_URL/api/login" `
    -Body $loginBody `
    -ContentType "application/json"
$token = $loginResp.access_token
if (-not $token) { throw "Login failed - check EMAIL / PASSWORD" }
Write-Log "Logged in."

$headers = @{ Authorization = "Bearer $token" }

# 2. Find the AFK bucket for this machine
Write-Log "Querying ActivityWatch buckets..."
$buckets = Invoke-RestMethod -Uri "$AW_URL/api/0/buckets/" -MaximumRedirection 5
$afkBucket = ($buckets.PSObject.Properties.Name | Where-Object { $_ -like "aw-watcher-afk_*" } | Select-Object -First 1)
if (-not $afkBucket) { throw "No AFK bucket found. Is ActivityWatch running?" }
Write-Log "Found bucket: $afkBucket"

# 3. Fetch events for the last $HOURS hours
$start = (Get-Date).ToUniversalTime().AddHours(-$HOURS).ToString("o")
$end   = (Get-Date).ToUniversalTime().ToString("o")
$eventsUrl = "$AW_URL/api/0/buckets/$afkBucket/events?start=$start&end=$end&limit=10000"
Write-Log "Fetching events from $start to $end..."
$awEvents = Invoke-RestMethod -Uri $eventsUrl

if ($awEvents.Count -eq 0) {
    Write-Log "No events to sync."
    exit 0
}

# 4. Map AW event format to ERP format
$erpEvents = $awEvents | ForEach-Object {
    @{
        timestamp = $_.timestamp
        duration  = $_.duration
        data      = @{ status = $_.data.status }
    }
}

$body = @{ events = $erpEvents } | ConvertTo-Json -Depth 5

# 5. POST to ERP
Write-Log "Syncing $($erpEvents.Count) events to ERP..."
$resp = Invoke-RestMethod -Method Post `
    -Uri "$ERP_URL/api/hr/activity/aw-sync" `
    -Body $body `
    -ContentType "application/json" `
    -Headers $headers
Write-Log "Done. Server synced $($resp.synced) events."
