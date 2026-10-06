import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { Employee, EmployeeService } from '../employees/employee.service';
import { Holiday, HolidayService } from '../holidays/holiday.service';
import { LeaveAdminService, LeaveRequestAdmin } from '../leave/leave-admin.service';
import { BiometricDevice, BiometricDeviceService } from '../../organisation/biometric-devices/biometric-device.service';
import {
  AttendanceAdminService, AttendanceRecordAdmin, AttendanceSession, AttendanceSummary,
} from './attendance-admin.service';

export type AttendanceView = 'daily' | 'monthly' | 'leave';
export type LeaveStatusFilter = 'all' | 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';
export type MonthlyRateFilter = 'all' | 'below75' | 'below90';

export interface WeekDayInfo {
  iso: string;
  label: string;
  dayNumber: number;
  isToday: boolean;
  isHoliday: boolean;
  holidayName: string | null;
  presentCount: number;
  leaveCount: number;
}

export interface MonthlyEmployeeRow {
  employeeId: string;
  employeeName: string;
  presentDays: number;
  lateDays: number;
  attendanceRate: number;
}

interface LeaveTypeBar {
  label: string;
  value: number;
  pct: number;
}

const LEAVE_STATUS_FILTER_OPTIONS: { value: LeaveStatusFilter; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'Approved', label: 'Approved' },
  { value: 'Pending', label: 'Pending' },
  { value: 'Rejected', label: 'Rejected' },
  { value: 'Cancelled', label: 'Cancelled' },
];

const LEAVE_STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

const MONTHLY_RATE_FILTER_OPTIONS: { value: MonthlyRateFilter; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'below90', label: 'Below 90%' },
  { value: 'below75', label: 'Below 75%' },
];

const MONTH_OPTIONS: SelectOption[] = Array.from({ length: 12 }, (_, i) => ({
  value: String(i + 1),
  label: new Date(2000, i, 1).toLocaleDateString('default', { month: 'long' }),
}));

// A fixed window (a few years back, one ahead) rather than every year the org
// has ever existed — this is a jump-to picker, not an archive browser, and
// leave requests can be booked slightly ahead of time.
function buildYearOptions(): SelectOption[] {
  const current = new Date().getFullYear();
  return Array.from({ length: 8 }, (_, i) => {
    const year = current - 6 + i;
    return { value: String(year), label: String(year) };
  });
}

// Formats using LOCAL calendar components, not `toISOString().slice(0, 10)` —
// that converts through UTC first, which silently shifts the date back a day
// for anyone in a positive UTC-offset timezone (e.g. IST) between midnight
// and their offset amount past midnight. That bug is what made the monthly
// report's day-range silently exclude "today" and undercount every employee.
function toIso(d: Date): string {
  const year = d.getFullYear();
  const month = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

function today(): string {
  return toIso(new Date());
}

// Monday-start week, independent of the browser locale's own week-start
// convention — this is an org-wide admin view, so it should look the same
// for every viewer regardless of their browser settings.
function mondayOf(dateIso: string): Date {
  const d = new Date(`${dateIso}T00:00:00`);
  const day = d.getDay();
  const diff = day === 0 ? -6 : 1 - day;
  d.setDate(d.getDate() + diff);
  return d;
}

const PAGE_SIZE = 20;

// Matches the "Still working"/"Checked out" stat-card tones (accent/success)
// above — a <canvas> chart can't resolve the app's CSS custom properties, so
// the same two colors are spelled out again here as hex.
const STATUS_CHART_COLORS = ['#7c3aed', '#16a34a'];

@Component({
  selector: 'app-attendance-admin',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    PageHeaderComponent,
    PaginationComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent,
    BaseChartDirective,
  ],
  templateUrl: './attendance-admin.component.html',
})
export class AttendanceAdminComponent implements OnInit {
  private readonly attendanceAdminService = inject(AttendanceAdminService);
  private readonly holidayService = inject(HolidayService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly biometricDeviceService = inject(BiometricDeviceService);
  private readonly employeeService = inject(EmployeeService);

  readonly breadcrumbs = [{ label: 'HR' }];
  readonly leaveStatusFilterOptions = LEAVE_STATUS_FILTER_OPTIONS;
  readonly monthlyRateFilterOptions = MONTHLY_RATE_FILTER_OPTIONS;
  readonly monthOptions = MONTH_OPTIONS;
  readonly yearOptions = buildYearOptions();

  view = signal<AttendanceView>('daily');

  date = today();
  records = signal<AttendanceRecordAdmin[]>([]);
  loading = signal(true);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedRecords = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.records().slice(start, start + this.pageSize);
  });

  checkedInCount = computed(() => this.records().length);
  checkedOutCount = computed(() => this.records().filter((r) => r.checkOutAt).length);
  stillInCount = computed(() => this.records().filter((r) => !r.checkOutAt).length);
  lateCount = computed(() => this.records().filter((r) => r.lateByMinutes !== null).length);

  hasStatusChartData = computed(() => this.checkedInCount() > 0);

  statusChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: ['Still working', 'Checked out'],
    datasets: [{
      data: [this.stillInCount(), this.checkedOutCount()],
      backgroundColor: STATUS_CHART_COLORS,
      borderWidth: 0,
    }],
  }));

  doughnutChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12 } } },
  };

  expandedRecordId = signal<string | null>(null);
  sessions = signal<AttendanceSession[]>([]);
  sessionsLoading = signal(false);

  // Biometric sync status — an optional strip, hidden entirely for tenants
  // with no devices registered (attendance entirely web/manual) rather than
  // showing an empty or permission-denied section.
  devices = signal<BiometricDevice[]>([]);
  devicesAvailable = signal(true);
  showDeviceStatus = computed(() => this.devicesAvailable() && this.devices().length > 0);
  enabledDeviceCount = computed(() => this.devices().filter((d) => d.isEnabled).length);
  staleDeviceCount = computed(() => this.devices().filter((d) => d.isEnabled && d.isStale).length);
  lastSyncedAt = computed<string | null>(() => {
    const timestamps = this.devices().map((d) => d.lastSyncedAt).filter((t): t is string => !!t);
    return timestamps.length === 0 ? null : timestamps.reduce((latest, t) => (t > latest ? t : latest));
  });

  // The weekly calendar strip. Present counts come straight from a day's
  // attendance records; "on leave" from approved leave requests spanning that
  // day; holidays from the org holiday list. There's deliberately no "Absent"
  // count here — the backend has no per-employee working-day/week-off model,
  // so a naive (headcount - present - leave) figure would misreport every
  // Saturday/Sunday as mass absenteeism.
  private holidays = signal<Holiday[]>([]);
  private approvedLeave = signal<LeaveRequestAdmin[]>([]);
  weekDays = signal<WeekDayInfo[]>([]);
  weekLoading = signal(true);

  weekRangeLabel = computed(() => {
    const days = this.weekDays();
    if (days.length === 0) return '';
    const start = new Date(`${days[0].iso}T00:00:00`);
    const end = new Date(`${days[6].iso}T00:00:00`);
    const startLabel = start.toLocaleDateString(undefined, { month: 'short', day: 'numeric' });
    const endLabel = end.toLocaleDateString(undefined, { month: 'short', day: 'numeric' });
    return `${startLabel} – ${endLabel}, ${end.getFullYear()}`;
  });

  async ngOnInit(): Promise<void> {
    await Promise.all([
      this.refresh(),
      this.loadDevices(),
      this.loadStaticCalendarData().then(() => this.loadWeek()),
    ]);
  }

  private async loadDevices(): Promise<void> {
    try {
      this.devices.set(await this.biometricDeviceService.getAll());
    } catch {
      this.devicesAvailable.set(false);
    }
  }

  private async loadStaticCalendarData(): Promise<void> {
    try {
      const [holidays, leave] = await Promise.all([this.holidayService.getAll(), this.leaveAdminService.getAll()]);
      this.holidays.set(holidays);
      this.approvedLeave.set(leave.filter((l) => l.status === 'Approved'));
    } catch {
      this.holidays.set([]);
      this.approvedLeave.set([]);
    }
  }

  private isInLoadedWeek(iso: string): boolean {
    const days = this.weekDays();
    return days.length > 0 && iso >= days[0].iso && iso <= days[6].iso;
  }

  async loadWeek(): Promise<void> {
    this.weekLoading.set(true);
    try {
      const monday = mondayOf(this.date);
      const isoDates = Array.from({ length: 7 }, (_, i) => {
        const d = new Date(monday);
        d.setDate(monday.getDate() + i);
        return toIso(d);
      });

      const counts = await Promise.all(
        isoDates.map((iso) => this.attendanceAdminService.getForDate(iso).then((r) => r.length).catch(() => 0)),
      );

      const holidayByDate = new Map(this.holidays().map((h) => [h.date, h.name]));
      const leave = this.approvedLeave();
      const todayIso = today();

      this.weekDays.set(
        isoDates.map((iso, i) => {
          const dateObj = new Date(`${iso}T00:00:00`);
          return {
            iso,
            label: dateObj.toLocaleDateString(undefined, { weekday: 'short' }),
            dayNumber: dateObj.getDate(),
            isToday: iso === todayIso,
            isHoliday: holidayByDate.has(iso),
            holidayName: holidayByDate.get(iso) ?? null,
            presentCount: counts[i],
            leaveCount: leave.filter((l) => iso >= l.startDate && iso <= l.endDate).length,
          };
        }),
      );
    } finally {
      this.weekLoading.set(false);
    }
  }

  async goToDate(iso: string): Promise<void> {
    const needsWeekReload = !this.isInLoadedWeek(iso);
    this.date = iso;
    this.page.set(1);
    await Promise.all([this.refresh(), ...(needsWeekReload ? [this.loadWeek()] : [])]);
  }

  async goToPreviousWeek(): Promise<void> {
    await this.shiftWeek(-7);
  }

  async goToNextWeek(): Promise<void> {
    await this.shiftWeek(7);
  }

  async goToToday(): Promise<void> {
    await this.goToDate(today());
  }

  private async shiftWeek(deltaDays: number): Promise<void> {
    const base = new Date(`${this.date}T00:00:00`);
    base.setDate(base.getDate() + deltaDays);
    await this.goToDate(toIso(base));
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.records.set(await this.attendanceAdminService.getForDate(this.date));
    } finally {
      this.loading.set(false);
    }
  }

  // ---- Tabs ----

  async setView(view: AttendanceView): Promise<void> {
    this.view.set(view);
    if (view === 'monthly' && this.monthlySummary() === null) await this.loadMonthly();
    if (view === 'leave' && this.allLeaveRequests().length === 0) await this.loadLeaveReport();
  }

  // ---- Monthly report ----

  monthlyYear = signal(new Date().getFullYear());
  monthlyMonth = signal(new Date().getMonth() + 1);
  monthlyLoading = signal(false);
  monthlySummary = signal<AttendanceSummary | null>(null);
  monthlyRows = signal<MonthlyEmployeeRow[]>([]);
  monthlyPage = signal(1);
  monthlySearch = signal('');
  monthlyRateFilter = signal<MonthlyRateFilter>('all');
  private activeEmployees = signal<Employee[]>([]);

  filteredMonthlyRows = computed(() => {
    const term = this.monthlySearch().trim().toLowerCase();
    const rateFilter = this.monthlyRateFilter();
    return this.monthlyRows()
      .filter((r) => !term || r.employeeName.toLowerCase().includes(term))
      .filter((r) => {
        if (rateFilter === 'below75') return r.attendanceRate < 75;
        if (rateFilter === 'below90') return r.attendanceRate < 90;
        return true;
      });
  });

  pagedMonthlyRows = computed(() => {
    const start = (this.monthlyPage() - 1) * this.pageSize;
    return this.filteredMonthlyRows().slice(start, start + this.pageSize);
  });

  monthlyLabel = computed(() =>
    new Date(this.monthlyYear(), this.monthlyMonth() - 1, 1).toLocaleDateString(undefined, { month: 'long', year: 'numeric' }),
  );
  monthlyMonthStr = computed(() => String(this.monthlyMonth()));
  monthlyYearStr = computed(() => String(this.monthlyYear()));

  async loadMonthly(): Promise<void> {
    this.monthlyLoading.set(true);
    try {
      if (this.activeEmployees().length === 0) {
        this.activeEmployees.set((await this.employeeService.getAll()).filter((e) => e.status === 'Active'));
      }

      const year = this.monthlyYear();
      const month = this.monthlyMonth();
      const summary = await this.attendanceAdminService.getSummary(year, month);
      this.monthlySummary.set(summary);

      const monthStart = new Date(year, month - 1, 1);
      const monthEnd = new Date(year, month, 0);
      const todayDate = new Date(`${today()}T00:00:00`);
      const elapsedEnd = monthEnd < todayDate ? monthEnd : todayDate;

      if (elapsedEnd < monthStart) {
        this.monthlyRows.set([]);
        return;
      }

      const isoDates: string[] = [];
      for (const d = new Date(monthStart); d <= elapsedEnd; d.setDate(d.getDate() + 1)) {
        isoDates.push(toIso(d));
      }

      const dayRecords = await Promise.all(
        isoDates.map((iso) => this.attendanceAdminService.getForDate(iso).catch(() => [] as AttendanceRecordAdmin[])),
      );

      const stats = new Map<string, { name: string; present: number; late: number }>();
      for (const employee of this.activeEmployees()) {
        stats.set(employee.id, { name: `${employee.firstName} ${employee.lastName}`, present: 0, late: 0 });
      }
      for (const dayList of dayRecords) {
        for (const record of dayList) {
          const entry = stats.get(record.employeeId) ?? { name: record.employeeName, present: 0, late: 0 };
          entry.present += 1;
          if (record.lateByMinutes !== null) entry.late += 1;
          stats.set(record.employeeId, entry);
        }
      }

      const workingDays = summary.workingDaysElapsed;
      this.monthlyPage.set(1);
      this.monthlyRows.set(
        Array.from(stats.entries())
          .map(([employeeId, s]) => ({
            employeeId,
            employeeName: s.name,
            presentDays: s.present,
            lateDays: s.late,
            attendanceRate: workingDays > 0 ? Math.min(100, Math.round((s.present / workingDays) * 100)) : 0,
          }))
          .sort((a, b) => a.attendanceRate - b.attendanceRate),
      );
    } finally {
      this.monthlyLoading.set(false);
    }
  }

  async goToPreviousMonth(): Promise<void> {
    await this.shiftMonth(-1);
  }

  async goToNextMonth(): Promise<void> {
    await this.shiftMonth(1);
  }

  async goToThisMonth(): Promise<void> {
    this.monthlyYear.set(new Date().getFullYear());
    this.monthlyMonth.set(new Date().getMonth() + 1);
    await this.loadMonthly();
  }

  private async shiftMonth(delta: number): Promise<void> {
    let year = this.monthlyYear();
    let month = this.monthlyMonth() + delta;
    if (month < 1) { month = 12; year -= 1; } else if (month > 12) { month = 1; year += 1; }
    this.monthlyYear.set(year);
    this.monthlyMonth.set(month);
    await this.loadMonthly();
  }

  async setMonthlyMonthValue(month: string): Promise<void> {
    this.monthlyMonth.set(Number(month));
    await this.loadMonthly();
  }

  async setMonthlyYearValue(year: string): Promise<void> {
    this.monthlyYear.set(Number(year));
    await this.loadMonthly();
  }

  setMonthlySearch(term: string): void {
    this.monthlySearch.set(term);
    this.monthlyPage.set(1);
  }

  setMonthlyRateFilter(filter: MonthlyRateFilter): void {
    this.monthlyRateFilter.set(filter);
    this.monthlyPage.set(1);
  }

  exportMonthlyCsv(): void {
    exportToCsv(
      `attendance-monthly-${this.monthlyYear()}-${String(this.monthlyMonth()).padStart(2, '0')}.csv`,
      this.filteredMonthlyRows().map((r) => ({
        Employee: r.employeeName,
        'Present days': r.presentDays,
        'Late days': r.lateDays,
        'Attendance rate %': r.attendanceRate,
      })),
    );
  }

  // ---- Leave report ----

  leaveYear = signal(new Date().getFullYear());
  leaveMonth = signal(new Date().getMonth() + 1);
  leaveLoading = signal(false);
  leaveStatusFilter = signal<LeaveStatusFilter>('Approved');
  leaveSearch = signal('');
  leavePage = signal(1);
  allLeaveRequests = signal<LeaveRequestAdmin[]>([]);

  leaveMonthLabel = computed(() =>
    new Date(this.leaveYear(), this.leaveMonth() - 1, 1).toLocaleDateString(undefined, { month: 'long', year: 'numeric' }),
  );
  leaveMonthStr = computed(() => String(this.leaveMonth()));
  leaveYearStr = computed(() => String(this.leaveYear()));

  filteredLeaveRequests = computed(() => {
    const year = this.leaveYear();
    const month = this.leaveMonth();
    const monthStartIso = `${year}-${String(month).padStart(2, '0')}-01`;
    const monthEndIso = toIso(new Date(year, month, 0));
    const status = this.leaveStatusFilter();
    const term = this.leaveSearch().trim().toLowerCase();

    return this.allLeaveRequests()
      .filter((l) => l.startDate <= monthEndIso && l.endDate >= monthStartIso)
      .filter((l) => status === 'all' || l.status === status)
      .filter((l) => !term || l.employeeName.toLowerCase().includes(term) || l.leaveType.toLowerCase().includes(term))
      .sort((a, b) => a.startDate.localeCompare(b.startDate));
  });

  pagedLeaveRequests = computed(() => {
    const start = (this.leavePage() - 1) * this.pageSize;
    return this.filteredLeaveRequests().slice(start, start + this.pageSize);
  });

  totalLeaveDays = computed(() => this.filteredLeaveRequests().reduce((sum, r) => sum + this.leaveDaysCount(r), 0));
  employeesOnLeaveCount = computed(() => new Set(this.filteredLeaveRequests().map((r) => r.employeeId)).size);

  leaveTypeBars = computed<LeaveTypeBar[]>(() => {
    const byType = new Map<string, number>();
    for (const r of this.filteredLeaveRequests()) {
      byType.set(r.leaveType, (byType.get(r.leaveType) ?? 0) + this.leaveDaysCount(r));
    }
    const max = Math.max(1, ...byType.values());
    return Array.from(byType.entries())
      .sort((a, b) => b[1] - a[1])
      .map(([label, value]) => ({ label, value, pct: Math.round((value / max) * 100) }));
  });

  async loadLeaveReport(): Promise<void> {
    this.leaveLoading.set(true);
    try {
      this.allLeaveRequests.set(await this.leaveAdminService.getAll());
    } finally {
      this.leaveLoading.set(false);
    }
  }

  setLeaveStatusFilter(status: LeaveStatusFilter): void {
    this.leaveStatusFilter.set(status);
    this.leavePage.set(1);
  }

  setLeaveSearch(term: string): void {
    this.leaveSearch.set(term);
    this.leavePage.set(1);
  }

  goToPreviousLeaveMonth(): void {
    this.shiftLeaveMonth(-1);
  }

  goToNextLeaveMonth(): void {
    this.shiftLeaveMonth(1);
  }

  goToThisLeaveMonth(): void {
    this.leaveYear.set(new Date().getFullYear());
    this.leaveMonth.set(new Date().getMonth() + 1);
    this.leavePage.set(1);
  }

  private shiftLeaveMonth(delta: number): void {
    let year = this.leaveYear();
    let month = this.leaveMonth() + delta;
    if (month < 1) { month = 12; year -= 1; } else if (month > 12) { month = 1; year += 1; }
    this.leaveYear.set(year);
    this.leaveMonth.set(month);
    this.leavePage.set(1);
  }

  setLeaveMonthValue(month: string): void {
    this.leaveMonth.set(Number(month));
    this.leavePage.set(1);
  }

  setLeaveYearValue(year: string): void {
    this.leaveYear.set(Number(year));
    this.leavePage.set(1);
  }

  leaveDaysCount(request: LeaveRequestAdmin): number {
    const start = new Date(`${request.startDate}T00:00:00`);
    const end = new Date(`${request.endDate}T00:00:00`);
    return Math.round((end.getTime() - start.getTime()) / 86_400_000) + 1;
  }

  leaveStatusTone(status: string): BadgeTone {
    return LEAVE_STATUS_TONES[status] ?? 'neutral';
  }

  exportLeaveCsv(): void {
    exportToCsv(
      `leave-report-${this.leaveYear()}-${String(this.leaveMonth()).padStart(2, '0')}.csv`,
      this.filteredLeaveRequests().map((r) => ({
        Employee: r.employeeName,
        Type: r.leaveType,
        Start: r.startDate,
        End: r.endDate,
        Days: this.leaveDaysCount(r),
        Status: r.status,
      })),
    );
  }

  // Lazily fetches the session breakdown only when a multi-session row is
  // expanded — a normal single-session day never needs this call.
  async toggleSessions(record: AttendanceRecordAdmin): Promise<void> {
    if (this.expandedRecordId() === record.id) {
      this.expandedRecordId.set(null);
      return;
    }

    this.expandedRecordId.set(record.id);
    this.sessionsLoading.set(true);
    try {
      this.sessions.set(await this.attendanceAdminService.getSessions(record.id));
    } finally {
      this.sessionsLoading.set(false);
    }
  }

  workedDuration(record: AttendanceRecordAdmin): string {
    if (!record.checkOutAt) return '—';
    const ms = new Date(record.checkOutAt).getTime() - new Date(record.checkInAt).getTime();
    const h = Math.floor(ms / 3_600_000);
    const m = Math.floor((ms % 3_600_000) / 60_000);
    return `${h}h ${m}m`;
  }

  attendanceAnomaly(record: AttendanceRecordAdmin): string | null {
    if (!record.checkOutAt) {
      const hoursIn = (Date.now() - new Date(record.checkInAt).getTime()) / 3_600_000;
      return hoursIn > 10 ? 'Forgotten checkout?' : null;
    }
    const durationMin = (new Date(record.checkOutAt).getTime() - new Date(record.checkInAt).getTime()) / 60_000;
    return durationMin < 5 ? 'Very short' : null;
  }

  exportCsv(): void {
    const rows = this.records().map((r) => ({
      Employee: r.employeeName,
      Date: r.date,
      'Check in': r.checkInAt,
      'Check out': r.checkOutAt ?? '',
      Source: r.source,
      Sessions: r.sessionCount,
      'Late (min)': r.lateByMinutes ?? '',
    }));
    exportToCsv(`attendance-${this.date}.csv`, rows);
  }
}
