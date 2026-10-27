import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ActivityService, ActivitySummaryDto, AppActivityDto, DayDetailDto, EmployeeDetailResponse } from './activity.service';

type RangeFilter = 'today' | '7d' | '30d' | 'custom';

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-activity-detail',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './activity-detail.component.html',
})
export class ActivityDetailComponent implements OnInit {
  private readonly activityService = inject(ActivityService);
  private readonly route = inject(ActivatedRoute);

  loading = signal(true);
  emp = signal<EmployeeDetailResponse | null>(null);
  selectedDay = signal<DayDetailDto | null>(null);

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
    const all: ActivitySummaryDto[] = this.emp()?.records ?? [];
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

  readonly totalActiveWeek = computed(() => {
    const records: ActivitySummaryDto[] = this.emp()?.records ?? [];
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() - 7);
    return records.filter(r => new Date(r.date) >= cutoff).reduce((s, r) => s + r.activeSeconds, 0);
  });

  readonly avgActivePerDay = computed(() => {
    const records: ActivitySummaryDto[] = this.emp()?.records ?? [];
    if (!records.length) return 0;
    return Math.round(records.reduce((s: number, r: ActivitySummaryDto) => s + r.activeSeconds, 0) / records.length);
  });

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('employeeId')!;
    try {
      this.emp.set(await this.activityService.getEmployeeDetail(id));
    } finally {
      this.loading.set(false);
    }
  }

  openDayDetail(date: string): void {
    const d = date.slice(0, 10);
    const rec = this.emp()?.records.find((r) => r.date.slice(0, 10) === d);
    if (!rec) return;
    const isToday = d === todayIso();
    this.selectedDay.set({
      date: rec.date,
      activeSeconds: rec.activeSeconds,
      idleSeconds: rec.idleSeconds,
      apps: isToday ? (this.emp()?.appActivitiesToday ?? []) : [],
    });
  }

  closeDayDetail(): void {
    this.selectedDay.set(null);
  }

  appBarWidthForDay(seconds: number, apps: AppActivityDto[]): string {
    const max = apps.length ? Math.max(...apps.map((a) => a.activeSeconds)) : 1;
    return `${Math.min(100, (seconds / max) * 100).toFixed(1)}%`;
  }

  statusLabel(): 'Active' | 'Idle' | 'Offline' {
    const e = this.emp();
    if (!e) return 'Offline';
    if (e.isActive) return 'Active';
    if (e.isOnline) return 'Idle';
    return 'Offline';
  }

  statusTone(): 'success' | 'warning' | 'neutral' {
    const e = this.emp();
    if (!e) return 'neutral';
    if (e.isActive) return 'success';
    if (e.isOnline) return 'warning';
    return 'neutral';
  }

  formatHours(seconds: number): string {
    const h = Math.floor(seconds / 3600);
    const m = Math.floor((seconds % 3600) / 60);
    return h > 0 ? `${h}h ${m}m` : `${m}m`;
  }

  barWidth(seconds: number): string {
    const maxSeconds = 9 * 3600;
    return `${Math.min(100, (seconds / maxSeconds) * 100).toFixed(1)}%`;
  }

  initials(name: string): string {
    return name.split(' ').map(p => p[0]).join('').slice(0, 2).toUpperCase();
  }

  friendlyAppName(raw: string): string {
    const map: Record<string, string> = {
      'EXCEL.EXE': 'Microsoft Excel',
      'WINWORD.EXE': 'Microsoft Word',
      'POWERPNT.EXE': 'PowerPoint',
      'OUTLOOK.EXE': 'Outlook',
      'Code.exe': 'VS Code',
      'code': 'VS Code',
      'WebStorm.exe': 'WebStorm',
      'idea64.exe': 'IntelliJ IDEA',
      'pycharm64.exe': 'PyCharm',
      'devenv.exe': 'Visual Studio',
      'rider64.exe': 'Rider',
      'chrome.exe': 'Google Chrome',
      'chrome': 'Google Chrome',
      'firefox.exe': 'Firefox',
      'firefox': 'Firefox',
      'msedge.exe': 'Microsoft Edge',
      'brave.exe': 'Brave',
      'notepad.exe': 'Notepad',
      'notepad++.exe': 'Notepad++',
      'WindowsTerminal.exe': 'Terminal',
      'powershell.exe': 'PowerShell',
      'cmd.exe': 'Command Prompt',
      'Teams.exe': 'Microsoft Teams',
      'slack.exe': 'Slack',
      'Slack': 'Slack',
      'zoom.exe': 'Zoom',
      'postman.exe': 'Postman',
      'DBeaver.exe': 'DBeaver',
      'ssms.exe': 'SQL Server Management Studio',
      'Figma.exe': 'Figma',
      'figma': 'Figma',
      'AdobeAcrobat.exe': 'Adobe Acrobat',
    };
    return map[raw] ?? raw.replace(/\.exe$/i, '');
  }

  appBarWidth(seconds: number): string {
    const apps = this.emp()?.appActivitiesToday ?? [] as AppActivityDto[];
    const max = apps.length ? Math.max(...apps.map((a: AppActivityDto) => a.activeSeconds)) : 1;
    return `${Math.min(100, (seconds / max) * 100).toFixed(1)}%`;
  }

  routeToLabel(route: string | null): string {
    if (!route) return '';
    const map: Record<string, string> = {
      '/hr/dashboard': 'HR Dashboard',
      '/hr/analytics': 'People Analytics',
      '/hr/directory': 'Directory',
      '/hr/employees': 'Employees',
      '/hr/onboarding': 'Onboarding',
      '/hr/offboarding': 'Offboarding',
      '/hr/assets': 'IT Assets',
      '/hr/employee-cases': 'Employee Cases',
      '/hr/skills': 'Skills',
      '/hr/training': 'Training',
      '/hr/surveys': 'Surveys',
      '/hr/review-cycles': 'Review Cycles',
      '/hr/recruitment': 'Recruitment',
      '/hr/org-chart': 'Org Chart',
      '/hr/attendance': 'Attendance',
      '/hr/attendance/face-enroll': 'Face Enrolment',
      '/hr/attendance/face-kiosk': 'Face Kiosk',
      '/hr/activity': 'Activity Monitor',
      '/hr/activity/my': 'My Activity',
      '/hr/leave': 'Leave',
      '/hr/leave/dashboard': 'Leave Dashboard',
      '/hr/leave/types': 'Leave Types',
      '/hr/leave/balances': 'Leave Balances',
      '/hr/approvals': 'Approvals',
      '/hr/calendar': 'HR Calendar',
      '/hr/my-team': 'My Team',
      '/hr/payroll': 'Payroll',
      '/payroll/dashboard': 'Payroll Dashboard',
      '/payroll/payslips': 'Payslip Explorer',
      '/payroll/compensation': 'Compensation',
      '/payroll/runs': 'Payroll Runs',
      '/payroll/loans': 'Loans',
      '/payroll/reimbursements': 'Reimbursements',
      '/finance/dashboard': 'Finance Dashboard',
      '/finance/invoices': 'Invoices',
      '/finance/bills': 'Bills',
      '/finance/journals': 'Journal Entries',
      '/finance/accounts': 'Chart of Accounts',
      '/finance/reports': 'Finance Reports',
      '/sales/dashboard': 'Sales Dashboard',
      '/sales/leads': 'Leads',
      '/sales/deals': 'Deals',
      '/sales/quotations': 'Quotations',
      '/sales/orders': 'Sales Orders',
      '/sales/customers': 'Customers',
      '/purchase/dashboard': 'Purchase Dashboard',
      '/purchase/orders': 'Purchase Orders',
      '/purchase/vendors': 'Vendors',
      '/inventory/dashboard': 'Inventory Dashboard',
      '/inventory/products': 'Products',
      '/inventory/warehouses': 'Warehouses',
      '/projects/dashboard': 'Projects Dashboard',
      '/my-workspace': 'My Workspace',
      '/my-tasks': 'My Tasks',
      '/my-leave': 'My Leave',
      '/my-performance': 'My Performance',
      '/my-documents': 'My Documents',
      '/my-payslips': 'My Payslips',
      '/my-reimbursements': 'My Reimbursements',
      '/my-training': 'My Training',
      '/my-cases': 'Raise a Concern',
      '/reports': 'Reports',
      '/organisation': 'Organisation',
    };
    // exact match first
    if (map[route]) return map[route];
    // prefix match — longest wins
    const match = Object.keys(map)
      .filter(k => route.startsWith(k))
      .sort((a, b) => b.length - a.length)[0];
    if (match) return map[match];
    // fallback: prettify the last segment
    const segment = route.split('/').filter(Boolean).pop() ?? route;
    return segment.replace(/-/g, ' ').replace(/\b\w/g, c => c.toUpperCase());
  }
}
