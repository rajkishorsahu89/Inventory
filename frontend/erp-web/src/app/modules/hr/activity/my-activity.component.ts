import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ActivityService, ActivitySummaryDto, AppActivityDto, DayDetailDto } from './activity.service';
import { ActivityTrackerService } from './activity-tracker.service';

type RangeFilter = 'today' | '7d' | '30d' | 'custom';

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-my-activity',
  standalone: true,
  imports: [DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './my-activity.component.html',
})
export class MyActivityComponent implements OnInit {
  private readonly activityService = inject(ActivityService);
  private readonly auth = inject(AuthService);
  private readonly http = inject(HttpClient);
  readonly tracker = inject(ActivityTrackerService);

  loading = signal(true);
  enabled = signal(false);
  records = signal<ActivitySummaryDto[]>([]);
  appActivitiesToday = signal<AppActivityDto[]>([]);
  showAwModal = signal(false);
  downloadEmail = signal('');
  selectedDay = signal<DayDetailDto | null>(null);
  dayDetailLoading = signal(false);

  rangeFilter = signal<RangeFilter>('30d');
  customFrom = signal('');
  customTo = signal('');

  readonly rangeOptions: { value: RangeFilter; label: string }[] = [
    { value: 'today', label: 'Today' },
    { value: '7d', label: '7 Days' },
    { value: '30d', label: '30 Days' },
    { value: 'custom', label: 'Custom' },
  ];

  readonly filteredRecords = computed(() => {
    const all = this.records();
    const filter = this.rangeFilter();
    if (filter === 'today') {
      const iso = todayIso();
      return all.filter((r) => r.date.slice(0, 10) === iso);
    }
    if (filter === '7d') {
      const cutoff = new Date();
      cutoff.setDate(cutoff.getDate() - 6);
      const cutoffIso = `${cutoff.getFullYear()}-${String(cutoff.getMonth() + 1).padStart(2, '0')}-${String(cutoff.getDate()).padStart(2, '0')}`;
      return all.filter((r) => r.date.slice(0, 10) >= cutoffIso);
    }
    if (filter === 'custom') {
      const from = this.customFrom();
      const to = this.customTo();
      return all.filter((r) => {
        const d = r.date.slice(0, 10);
        return (!from || d >= from) && (!to || d <= to);
      });
    }
    return all;
  });

  readonly rangeTotalActive = computed(() => this.filteredRecords().reduce((s, r) => s + r.activeSeconds, 0));
  readonly rangeTotalIdle = computed(() => this.filteredRecords().reduce((s, r) => s + r.idleSeconds, 0));
  readonly rangeDays = computed(() => this.filteredRecords().length);

  async ngOnInit(): Promise<void> {
    try {
      const res = await this.activityService.getMy();
      this.enabled.set(res.enabled);
      this.records.set(res.records);
      this.appActivitiesToday.set(res.appActivitiesToday ?? []);
    } finally {
      this.loading.set(false);
    }
  }

  async openDayDetail(date: string): Promise<void> {
    this.dayDetailLoading.set(true);
    this.selectedDay.set(null);
    try {
      const detail = await this.activityService.getMyDayDetail(date);
      this.selectedDay.set(detail);
    } finally {
      this.dayDetailLoading.set(false);
    }
  }

  closeDayDetail(): void {
    this.selectedDay.set(null);
    this.dayDetailLoading.set(false);
  }

  async openAwModal(): Promise<void> {
    let email = this.auth.email();
    if (!email) {
      try {
        const me = await firstValueFrom(this.http.get<{ email: string }>('/api/users/me'));
        email = me.email;
        this.auth.setEmail(email);
      } catch { /* leave blank if fetch fails */ }
    }
    this.downloadEmail.set(email ?? '');
    this.showAwModal.set(true);
  }

  formatHours(seconds: number): string {
    const h = Math.floor(seconds / 3600);
    const m = Math.floor((seconds % 3600) / 60);
    return h > 0 ? `${h}h ${m}m` : `${m}m`;
  }

  barWidth(seconds: number): string {
    const maxSeconds = 9 * 3600; // 9h reference
    return `${Math.min(100, (seconds / maxSeconds) * 100).toFixed(1)}%`;
  }

  friendlyAppName(raw: string): string {
    const map: Record<string, string> = {
      'EXCEL.EXE': 'Microsoft Excel', 'WINWORD.EXE': 'Microsoft Word',
      'POWERPNT.EXE': 'PowerPoint', 'OUTLOOK.EXE': 'Outlook',
      'Code.exe': 'VS Code', 'code': 'VS Code',
      'WebStorm.exe': 'WebStorm', 'idea64.exe': 'IntelliJ IDEA',
      'devenv.exe': 'Visual Studio', 'chrome.exe': 'Google Chrome',
      'chrome': 'Google Chrome', 'firefox.exe': 'Firefox',
      'msedge.exe': 'Microsoft Edge', 'Teams.exe': 'Microsoft Teams',
      'slack.exe': 'Slack', 'Slack': 'Slack', 'zoom.exe': 'Zoom',
      'WindowsTerminal.exe': 'Terminal', 'powershell.exe': 'PowerShell',
      'notepad++.exe': 'Notepad++', 'postman.exe': 'Postman',
      'Figma.exe': 'Figma', 'figma': 'Figma',
    };
    return map[raw] ?? raw.replace(/\.exe$/i, '');
  }

  appBarWidth(seconds: number): string {
    const apps = this.appActivitiesToday();
    const max = apps.length ? Math.max(...apps.map((a: AppActivityDto) => a.activeSeconds)) : 1;
    return `${Math.min(100, (seconds / max) * 100).toFixed(1)}%`;
  }

  appBarWidthForDay(seconds: number, apps: AppActivityDto[]): string {
    const max = apps.length ? Math.max(...apps.map(a => a.activeSeconds)) : 1;
    return `${Math.min(100, (seconds / max) * 100).toFixed(1)}%`;
  }

  downloadSyncScript(): void {
    const email = this.downloadEmail().trim() || 'you@company.com';
    // In dev the browser hits localhost:4200 which proxies to :5081.
    // PowerShell talks directly to the API, so use the real API origin.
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
      '    Write-Host "$(Get-Date -Format \'HH:mm:ss\') $msg"',
      '}',
      '',
      '# Register as a scheduled task and exit',
      'if ($Setup) {',
      '    $scriptPath = $MyInvocation.MyCommand.Path',
      '    $action  = New-ScheduledTaskAction -Execute "powershell.exe" `',
      '               -Argument "-WindowStyle Hidden -NonInteractive -File `"$scriptPath`""',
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

    // UTF-8 BOM so PowerShell reads the file correctly on Windows
    const bom = '\uFEFF';
    const script = bom + lines.join('\r\n');
    const blob = new Blob([script], { type: 'text/plain;charset=utf-8' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = 'aw-sync.ps1';
    a.click();
    URL.revokeObjectURL(a.href);
  }
}
