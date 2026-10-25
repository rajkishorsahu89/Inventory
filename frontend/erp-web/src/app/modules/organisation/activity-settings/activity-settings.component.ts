import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ActivitySettingsService } from './activity-settings.service';

@Component({
  selector: 'app-activity-settings',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './activity-settings.component.html',
})
export class ActivitySettingsComponent implements OnInit {
  private readonly service = inject(ActivitySettingsService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);
  activityMonitoringEnabled = signal(false);
  activityWatchSyncEnabled = signal(false);
  downloadEmail = signal('');

  async ngOnInit(): Promise<void> {
    try {
      const s = await this.service.get();
      this.activityMonitoringEnabled.set(s.activityMonitoringEnabled);
      this.activityWatchSyncEnabled.set(s.activityWatchSyncEnabled);
    } finally {
      this.loading.set(false);
    }
  }

  downloadSyncScript(): void {
    const email = this.downloadEmail().trim() || 'you@company.com';
    const origin = window.location.origin;
    const url = origin.includes('localhost:4200') ? 'http://localhost:5081' : origin;
    const lines = [
      '<#',
      '.SYNOPSIS',
      '    Syncs ActivityWatch AFK events to the ERP activity dashboard.',
      '',
      '.DESCRIPTION',
      '    Reads the last N hours of AFK events from the local ActivityWatch server',
      '    (http://localhost:5600) and POSTs them to the ERP endpoint.',
      '',
      '    Setup:',
      '      1. Install ActivityWatch from https://activitywatch.net',
      '      2. Fill in your PASSWORD below.',
      '      3. Run once with -Setup to register the Task Scheduler job:',
      '           powershell -File "aw-sync.ps1" -Setup',
      '      After that it syncs automatically every 30 minutes.',
      '',
      '.NOTES',
      '    Requires ActivityWatch running on localhost:5600.',
      '    AFK data comes from the bucket named "aw-watcher-afk_<hostname>".',
      '#>',
      '',
      'param([switch]$Setup)',
      '',
      '# --- Configuration ---',
      `$ERP_URL  = "${url}"`,
      `$EMAIL    = "${email}"`,
      '$PASSWORD = "yourpassword"    # <-- fill in your ERP password',
      '$AW_URL   = "http://localhost:5600"',
      '$HOURS    = 25',
      '# ---------------------',
      '',
      'Set-StrictMode -Version Latest',
      '$ErrorActionPreference = "Stop"',
      '',
      'function Write-Log($msg) {',
      "    Write-Host \"$(Get-Date -Format 'HH:mm:ss') $msg\"",
      '}',
      '',
      '# Register as a scheduled task and exit',
      'if ($Setup) {',
      '    $scriptPath = $MyInvocation.MyCommand.Path',
      '    $action  = New-ScheduledTaskAction -Execute "powershell.exe" `',
      '               -Argument "-NonInteractive -File `"$scriptPath`""',
      '    $trigger = New-ScheduledTaskTrigger -RepetitionInterval (New-TimeSpan -Minutes 30) `',
      '               -Once -At (Get-Date)',
      '    Register-ScheduledTask -TaskName "ERP ActivityWatch Sync" `',
      '        -Action $action -Trigger $trigger -RunLevel Highest -Force | Out-Null',
      '    Write-Host "Done. Syncing every 30 minutes automatically."',
      '    exit 0',
      '}',
      '',
      '# 1. Login to ERP and get JWT',
      'Write-Log "Logging in to ERP..."',
      '$loginBody = @{ email = $EMAIL; password = $PASSWORD } | ConvertTo-Json',
      '$loginResp = Invoke-RestMethod -Method Post `',
      '    -Uri "$ERP_URL/api/login" `',
      '    -Body $loginBody `',
      '    -ContentType "application/json"',
      '$token = $loginResp.access_token',
      'if (-not $token) { throw "Login failed - check EMAIL / PASSWORD" }',
      'Write-Log "Logged in."',
      '',
      '$headers = @{ Authorization = "Bearer $token" }',
      '',
      '# 2. Find the AFK bucket for this machine',
      'Write-Log "Querying ActivityWatch buckets..."',
      '$buckets = Invoke-RestMethod -Uri "$AW_URL/api/0/buckets/" -MaximumRedirection 5',
      '$afkBucket = ($buckets.PSObject.Properties.Name | Where-Object { $_ -like "aw-watcher-afk_*" } | Select-Object -First 1)',
      'if (-not $afkBucket) { throw "No AFK bucket found. Is ActivityWatch running?" }',
      'Write-Log "Found bucket: $afkBucket"',
      '',
      '# 3. Fetch events for the last $HOURS hours',
      '$start = (Get-Date).ToUniversalTime().AddHours(-$HOURS).ToString("o")',
      '$end   = (Get-Date).ToUniversalTime().ToString("o")',
      '$eventsUrl = "$AW_URL/api/0/buckets/$afkBucket/events?start=$start" + "&end=$end&limit=10000"',
      'Write-Log "Fetching events..."',
      '$awEvents = Invoke-RestMethod -Uri $eventsUrl',
      '',
      'if ($awEvents.Count -eq 0) {',
      '    Write-Log "No events to sync."',
      '    exit 0',
      '}',
      '',
      '# 4. Map AW event format to ERP format',
      '$erpEvents = $awEvents | ForEach-Object {',
      '    @{',
      '        timestamp = $_.timestamp',
      '        duration  = $_.duration',
      '        data      = @{ status = $_.data.status }',
      '    }',
      '}',
      '',
      '$body = @{ events = $erpEvents } | ConvertTo-Json -Depth 5',
      '',
      '# 5. POST to ERP',
      'Write-Log "Syncing $($erpEvents.Count) events to ERP..."',
      '$resp = Invoke-RestMethod -Method Post `',
      '    -Uri "$ERP_URL/api/hr/activity/aw-sync" `',
      '    -Body $body `',
      '    -ContentType "application/json" `',
      '    -Headers $headers',
      'Write-Log "Done. Server synced $($resp.synced) events."',
    ];

    const bom = '\uFEFF';
    const script = bom + lines.join('\r\n');
    const blob = new Blob([script], { type: 'text/plain;charset=utf-8' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = 'aw-sync.ps1';
    a.click();
    URL.revokeObjectURL(a.href);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    try {
      await this.service.update({
        activityMonitoringEnabled: this.activityMonitoringEnabled(),
        activityWatchSyncEnabled: this.activityWatchSyncEnabled(),
      });
      this.toast.success('Activity monitoring settings saved.');
    } catch {
      this.toast.error('Could not save settings — try again.');
    } finally {
      this.saving.set(false);
    }
  }
}
