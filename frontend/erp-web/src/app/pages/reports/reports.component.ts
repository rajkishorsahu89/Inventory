import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { AttendanceAdminService, AttendanceRecordAdmin } from '../../modules/hr/attendance/attendance-admin.service';
import { Training, TrainingService } from '../../modules/hr/training/training.service';
import { Employee, EmployeeService } from '../../modules/hr/employees/employee.service';
import { LeaveAdminService, LeaveRequestAdmin } from '../../modules/hr/leave/leave-admin.service';
import { ApplicationSourceSummary, JobPosting, RecruitmentService } from '../../modules/hr/recruitment/recruitment.service';
import { OpportunityService, PipelineStageSummary } from '../../modules/crm/opportunities/opportunity.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { PayrollRunService, PayrollRunSummary } from '../../modules/payroll/runs/payroll-run.service';
import { AttendanceSummary, ReportsService } from './reports.service';

interface MonthlyBar {
  label: string;
  value: number;
  pct: number;
}

interface StageBar {
  stage: string;
  count: number;
  pct: number;
}

interface WeekdayAttendanceBar {
  label: string;
  present: number;
  late: number;
  pct: number;
}

const APPLICATION_STAGE_ORDER = ['Applied', 'Screening', 'Interview', 'Offer', 'Hired', 'Rejected'];
const WEEKDAY_LABELS = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];

// Matches the tone tokens used throughout the app so charts read with
// the same language as stat cards and badges on the same page.
const CHART_PALETTE = ['#4f46e5', '#16a34a', '#d97706', '#7c3aed', '#0ea5e9', '#db2777'];

function toIso(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

function mondayOfThisWeek(): Date {
  const d = new Date();
  d.setHours(0, 0, 0, 0);
  const day = d.getDay();
  d.setDate(d.getDate() + (day === 0 ? -6 : 1 - day));
  return d;
}

const SOURCE_LABELS: Record<string, string> = {
  CareerSite: 'Career site',
  Referral: 'Referral',
  JobBoard: 'Job board',
  Agency: 'Agency',
  SocialMedia: 'Social media',
  Other: 'Other',
};

const PIPELINE_STAGE_ORDER = ['Qualification', 'Proposal', 'Negotiation'];

const TENURE_BRACKETS = ['< 6 mo', '6–12 mo', '1–2 yr', '2–5 yr', '5+ yr'];

function leaveDays(startDate: string, endDate: string): number {
  const start = new Date(startDate);
  const end = new Date(endDate);
  return Math.max(1, Math.round((end.getTime() - start.getTime()) / 86_400_000) + 1);
}

function tenureBracket(joinDate: string, now: Date): string {
  const joined = new Date(joinDate);
  const months = (now.getFullYear() - joined.getFullYear()) * 12 + now.getMonth() - joined.getMonth();
  if (months < 6) return '< 6 mo';
  if (months < 12) return '6–12 mo';
  if (months < 24) return '1–2 yr';
  if (months < 60) return '2–5 yr';
  return '5+ yr';
}

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [
    FormsModule, BaseChartDirective,
    ButtonComponent, CardComponent, EmptyStateComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './reports.component.html',
})
export class ReportsComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly reportsService = inject(ReportsService);
  private readonly recruitmentService = inject(RecruitmentService);
  private readonly opportunityService = inject(OpportunityService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly attendanceAdminService = inject(AttendanceAdminService);
  private readonly trainingService = inject(TrainingService);
  private readonly toast = inject(ToastService);

  readonly currentYear = new Date().getFullYear();
  downloadingLeaveLiability = signal(false);

  loading = signal(true);
  employees = signal<Employee[]>([]);
  trainings = signal<Training[]>([]);
  payrollRuns = signal<PayrollRunSummary[]>([]);
  attendanceSummary = signal<AttendanceSummary | null>(null);
  sourceSummary = signal<ApplicationSourceSummary[]>([]);
  pipelineByStage = signal<PipelineStageSummary[]>([]);

  totalPipelineValue = computed(() => this.pipelineByStage().reduce((sum, s) => sum + s.totalValue, 0));
  totalOpenDeals = computed(() => this.pipelineByStage().reduce((sum, s) => sum + s.count, 0));

  pipelineBars = computed<MonthlyBar[]>(() => {
    const byStage = new Map(this.pipelineByStage().map((s) => [s.stage, s.totalValue]));
    const max = Math.max(1, ...this.pipelineByStage().map((s) => s.totalValue));
    return PIPELINE_STAGE_ORDER.map((stage) => ({
      label: stage,
      value: byStage.get(stage) ?? 0,
      pct: Math.round(((byStage.get(stage) ?? 0) / max) * 100),
    }));
  });

  totalEmployees = computed(() => this.employees().length);
  activeEmployees = computed(() => this.employees().filter((e) => e.status === 'Active').length);
  offboardedEmployees = computed(() => this.employees().filter((e) => e.status === 'Offboarded').length);

  attritionRate = computed(() => {
    const total = this.activeEmployees() + this.offboardedEmployees();
    return total === 0 ? 0 : Math.round((this.offboardedEmployees() / total) * 100);
  });

  avgTenureLabel = computed(() => {
    const active = this.employees().filter((e) => e.status === 'Active');
    if (!active.length) return '—';
    const now = new Date();
    const totalMonths = active.reduce((sum, e) => {
      const joined = new Date(e.dateOfJoining);
      return sum + (now.getFullYear() - joined.getFullYear()) * 12 + (now.getMonth() - joined.getMonth());
    }, 0);
    const avgMonths = totalMonths / active.length;
    if (avgMonths < 12) return `${Math.round(avgMonths)} mo`;
    return `${(avgMonths / 12).toFixed(1)} yr`;
  });

  readonly tenureChartData = computed<ChartData<'doughnut'>>(() => {
    const now = new Date();
    const counts = new Map(TENURE_BRACKETS.map((b) => [b, 0]));
    for (const e of this.employees().filter((e) => e.status === 'Active')) {
      const bracket = tenureBracket(e.dateOfJoining, now);
      counts.set(bracket, (counts.get(bracket) ?? 0) + 1);
    }
    return {
      labels: TENURE_BRACKETS,
      datasets: [{
        data: TENURE_BRACKETS.map((b) => counts.get(b) ?? 0),
        backgroundColor: CHART_PALETTE,
        borderWidth: 0,
        hoverOffset: 6,
      }],
    };
  });

  readonly tenureChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  // Leave analytics
  allLeave = signal<LeaveRequestAdmin[]>([]);

  approvedLeaveThisYear = computed(() => {
    const year = String(this.currentYear);
    return this.allLeave().filter((l) => l.status === 'Approved' && l.startDate.startsWith(year));
  });

  totalApprovedLeaveDays = computed(() =>
    this.approvedLeaveThisYear().reduce((sum, l) => sum + leaveDays(l.startDate, l.endDate), 0)
  );

  avgLeaveDaysPerEmployee = computed(() => {
    const active = this.activeEmployees();
    return active > 0 ? (this.totalApprovedLeaveDays() / active).toFixed(1) : '0';
  });

  readonly leaveByDeptChartData = computed<ChartData<'bar'>>(() => {
    const deptDays = new Map<string, number>();
    for (const leave of this.approvedLeaveThisYear()) {
      const emp = this.employees().find((e) => e.id === leave.employeeId);
      const dept = emp?.departmentName ?? 'Unassigned';
      deptDays.set(dept, (deptDays.get(dept) ?? 0) + leaveDays(leave.startDate, leave.endDate));
    }
    const sorted = [...deptDays.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: sorted.map(([dept]) => dept),
      datasets: [{
        label: 'Days taken',
        data: sorted.map(([, n]) => n),
        backgroundColor: CHART_PALETTE[4],
        borderRadius: 4,
        maxBarThickness: 32,
      }],
    };
  });

  hasLeaveAnalyticsData = computed(() => this.approvedLeaveThisYear().length > 0);
  leaveByDeptChartHeight = computed(() => Math.max(120, (this.leaveByDeptChartData().labels?.length ?? 0) * 36));

  pendingLeaveCount = signal(0);
  jobPostings = signal<JobPosting[]>([]);
  openPostingsCount = computed(() => this.jobPostings().filter((p) => p.status === 'Open').length);

  applicationsByStage = signal<Record<string, number>>({});
  totalApplicationsCount = computed(() => Object.values(this.applicationsByStage()).reduce((sum, n) => sum + n, 0));
  applicationStageBars = computed<StageBar[]>(() => {
    const byStage = this.applicationsByStage();
    const total = this.totalApplicationsCount();
    return APPLICATION_STAGE_ORDER.map((stage) => ({
      stage,
      count: byStage[stage] ?? 0,
      pct: total > 0 ? Math.round(((byStage[stage] ?? 0) / total) * 100) : 0,
    })).filter((bar) => bar.count > 0);
  });

  weeklyAttendance = signal<WeekdayAttendanceBar[]>([]);
  weeklyAttendanceLoading = signal(true);
  totalWeeklyCheckIns = computed(() => this.weeklyAttendance().reduce((sum, d) => sum + d.present + d.late, 0));

  // Month range filter — drives hiresByMonth below.
  hiresMonthRange = signal<3 | 6 | 12>(6);

  hiresByMonth = computed<MonthlyBar[]>(() => {
    const months = this.lastNMonths(this.hiresMonthRange());
    const counts = new Map<string, number>(months.map((m) => [m.key, 0]));
    for (const employee of this.employees()) {
      const key = employee.dateOfJoining.slice(0, 7);
      if (counts.has(key)) counts.set(key, (counts.get(key) ?? 0) + 1);
    }
    const max = Math.max(1, ...counts.values());
    return months.map((m) => ({
      label: m.label,
      value: counts.get(m.key) ?? 0,
      pct: Math.round(((counts.get(m.key) ?? 0) / max) * 100),
    }));
  });

  newHiresThisMonth = computed(() => this.hiresByMonth().at(-1)?.value ?? 0);

  payrollCostByPeriod = computed<MonthlyBar[]>(() => {
    const completed = this.payrollRuns()
      .filter((r) => r.status === 'Completed')
      .sort((a, b) => a.payPeriodYear - b.payPeriodYear || a.payPeriodMonth - b.payPeriodMonth)
      .slice(-6);
    const max = Math.max(1, ...completed.map((r) => r.totalNetPay));
    return completed.map((r) => ({
      label: new Date(r.payPeriodYear, r.payPeriodMonth - 1, 1).toLocaleString('default', { month: 'short', year: '2-digit' }),
      value: r.totalNetPay,
      pct: Math.round((r.totalNetPay / max) * 100),
    }));
  });

  // ── Chart.js data ──────────────────────────────────────────────────────────

  readonly hiresChartData = computed<ChartData<'bar'>>(() => {
    const bars = this.hiresByMonth();
    return {
      labels: bars.map((b) => b.label),
      datasets: [{
        label: 'New hires',
        data: bars.map((b) => b.value),
        backgroundColor: CHART_PALETTE[0],
        borderRadius: 4,
        maxBarThickness: 32,
      }],
    };
  });

  readonly payrollChartData = computed<ChartData<'bar'>>(() => {
    const bars = this.payrollCostByPeriod();
    return {
      labels: bars.map((b) => b.label),
      datasets: [{
        label: 'Net pay',
        data: bars.map((b) => b.value),
        backgroundColor: CHART_PALETTE[1],
        borderRadius: 4,
        maxBarThickness: 32,
      }],
    };
  });

  readonly pipelineChartData = computed<ChartData<'bar'>>(() => {
    const byStage = new Map(this.pipelineByStage().map((s) => [s.stage, s.totalValue]));
    return {
      labels: PIPELINE_STAGE_ORDER,
      datasets: [{
        label: 'Pipeline value',
        data: PIPELINE_STAGE_ORDER.map((stage) => byStage.get(stage) ?? 0),
        backgroundColor: CHART_PALETTE[0],
        borderRadius: 4,
        maxBarThickness: 32,
      }],
    };
  });

  readonly weeklyAttendanceChartData = computed<ChartData<'bar'>>(() => {
    const days = this.weeklyAttendance();
    return {
      labels: days.map((d) => d.label),
      datasets: [
        {
          label: 'On time',
          data: days.map((d) => d.present),
          backgroundColor: CHART_PALETTE[1],
          borderRadius: 4,
          maxBarThickness: 48,
        },
        {
          label: 'Late',
          data: days.map((d) => d.late),
          backgroundColor: CHART_PALETTE[2],
          borderRadius: 4,
          maxBarThickness: 48,
        },
      ],
    };
  });

  readonly deptHeadcountChartData = computed<ChartData<'bar'>>(() => {
    const counts = new Map<string, number>();
    for (const e of this.employees()) {
      if (e.status !== 'Active') continue;
      const dept = e.departmentName ?? 'Unassigned';
      counts.set(dept, (counts.get(dept) ?? 0) + 1);
    }
    const sorted = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: sorted.map(([dept]) => dept),
      datasets: [{
        label: 'Headcount',
        data: sorted.map(([, n]) => n),
        backgroundColor: CHART_PALETTE[3],
        borderRadius: 4,
        maxBarThickness: 32,
      }],
    };
  });

  hasDeptData = computed(() => this.employees().some((e) => e.status === 'Active'));
  deptChartHeight = computed(() => Math.max(160, (this.deptHeadcountChartData().labels?.length ?? 0) * 36));

  // Headcount trend — active employees who joined on or before each month
  readonly headcountTrendData = computed<ChartData<'line'>>(() => {
    const months = this.lastNMonths(12);
    const active = this.employees().filter((e) => e.status === 'Active');
    const data = months.map((m) => active.filter((e) => e.dateOfJoining.slice(0, 7) <= m.key).length);
    return {
      labels: months.map((m) => m.label),
      datasets: [{
        label: 'Active headcount',
        data,
        borderColor: CHART_PALETTE[0],
        backgroundColor: CHART_PALETTE[0] + '20',
        borderWidth: 2,
        pointRadius: 3,
        fill: true,
        tension: 0.3,
      }],
    };
  });

  readonly headcountTrendOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false } },
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
    },
  };

  // Training stats
  publishedTrainings = computed(() => this.trainings().filter((t) => t.status === 'Published').length);
  totalEnrollments = computed(() => this.trainings().reduce((s, t) => s + t.enrollmentCount, 0));
  totalCompletions = computed(() => this.trainings().reduce((s, t) => s + t.completedCount, 0));
  trainingCompletionRate = computed(() => {
    const enrolled = this.totalEnrollments();
    return enrolled === 0 ? 0 : Math.round((this.totalCompletions() / enrolled) * 100);
  });

  readonly trainingStatusChartData = computed<ChartData<'doughnut'>>(() => {
    const draft = this.trainings().filter((t) => t.status === 'Draft').length;
    const published = this.trainings().filter((t) => t.status === 'Published').length;
    const archived = this.trainings().filter((t) => t.status === 'Archived').length;
    return {
      labels: ['Published', 'Draft', 'Archived'],
      datasets: [{
        data: [published, draft, archived],
        backgroundColor: [CHART_PALETTE[1], CHART_PALETTE[0], '#94a3b8'],
        borderWidth: 0,
        hoverOffset: 6,
      }],
    };
  });

  readonly trainingDonutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  // Chart type toggles
  workforceReportChartType = signal<'doughnut' | 'pie'>('doughnut');
  sourceChartType = signal<'doughnut' | 'pie'>('doughnut');
  appStageChartType = signal<'doughnut' | 'pie'>('doughnut');

  // Workforce status circular chart
  readonly workforceReportChartData = computed<ChartData<'doughnut'>>(() => {
    const counts = new Map<string, number>();
    for (const e of this.employees()) counts.set(e.status, (counts.get(e.status) ?? 0) + 1);
    const entries = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: entries.map(([s]) => s),
      datasets: [{ data: entries.map(([, n]) => n), backgroundColor: entries.map((_, i) => CHART_PALETTE[i % CHART_PALETTE.length]), borderWidth: 0, hoverOffset: 6 }],
    };
  });

  // Recruitment source circular chart
  readonly sourcePieChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: this.sourceSummary().map((s) => SOURCE_LABELS[s.source] ?? s.source),
    datasets: [{ data: this.sourceSummary().map((s) => s.totalApplications), backgroundColor: this.sourceSummary().map((_, i) => CHART_PALETTE[i % CHART_PALETTE.length]), borderWidth: 0, hoverOffset: 6 }],
  }));

  // Application stage circular chart
  readonly appStagePieChartData = computed<ChartData<'doughnut'>>(() => {
    const stageColors: Record<string, string> = {
      Applied: CHART_PALETTE[0], Screening: CHART_PALETTE[3], Interview: CHART_PALETTE[2],
      Offer: CHART_PALETTE[4], Hired: CHART_PALETTE[1], Rejected: '#ef4444',
    };
    const bars = this.applicationStageBars();
    return {
      labels: bars.map((b) => b.stage),
      datasets: [{ data: bars.map((b) => b.count), backgroundColor: bars.map((b) => stageColors[b.stage] ?? CHART_PALETTE[0]), borderWidth: 0, hoverOffset: 6 }],
    };
  });

  // Computed options per chart type
  readonly workforceReportChartOptions = computed<ChartConfiguration<'doughnut'>['options']>(() => ({
    responsive: true, maintainAspectRatio: false,
    cutout: this.workforceReportChartType() === 'doughnut' ? '68%' : 0,
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  }));

  readonly sourceChartOptions = computed<ChartConfiguration<'doughnut'>['options']>(() => ({
    responsive: true, maintainAspectRatio: false,
    cutout: this.sourceChartType() === 'doughnut' ? '68%' : 0,
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  }));

  readonly appStageChartOptions = computed<ChartConfiguration<'doughnut'>['options']>(() => ({
    responsive: true, maintainAspectRatio: false,
    cutout: this.appStageChartType() === 'doughnut' ? '68%' : 0,
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  }));

  // ── Chart options ──────────────────────────────────────────────────────────

  readonly barHorizOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    indexAxis: 'y',
    plugins: { legend: { display: false } },
    scales: {
      x: { ticks: { precision: 0 }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
      y: { grid: { display: false } },
    },
  };

  readonly payrollBarOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    indexAxis: 'y',
    plugins: { legend: { display: false } },
    scales: {
      x: {
        ticks: {
          callback(val) {
            const n = typeof val === 'number' ? val : parseFloat(String(val));
            if (n >= 100000) return `₹${(n / 100000).toFixed(1)}L`;
            if (n >= 1000) return `₹${(n / 1000).toFixed(0)}K`;
            return `₹${n}`;
          },
        },
        grid: { color: 'rgba(148, 152, 176, 0.15)' },
      },
      y: { grid: { display: false } },
    },
  };

  readonly weeklyBarOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'bottom', labels: { boxWidth: 10, padding: 14, font: { size: 12 } } },
    },
    scales: {
      x: { stacked: true, grid: { display: false } },
      y: { stacked: true, ticks: { precision: 0 }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
    },
  };

  async ngOnInit(): Promise<void> {
    const now = new Date();
    const [employees, payrollRuns, attendanceSummary, sourceSummary, pipelineByStage, pendingLeave, jobPostings, allLeave, trainings] = await Promise.allSettled([
      this.employeeService.getAll(),
      this.payrollRunService.getAll(),
      this.reportsService.getAttendanceSummary(now.getFullYear(), now.getMonth() + 1),
      this.recruitmentService.getSourceSummary(),
      this.opportunityService.getPipelineByStage(),
      this.leaveAdminService.getPending(),
      this.recruitmentService.getJobPostings(),
      this.leaveAdminService.getAll(),
      this.trainingService.getAll(),
    ]);

    if (employees.status === 'fulfilled') this.employees.set(employees.value);
    if (payrollRuns.status === 'fulfilled') this.payrollRuns.set(payrollRuns.value);
    if (attendanceSummary.status === 'fulfilled') this.attendanceSummary.set(attendanceSummary.value);
    if (sourceSummary.status === 'fulfilled') this.sourceSummary.set(sourceSummary.value);
    if (pipelineByStage.status === 'fulfilled') this.pipelineByStage.set(pipelineByStage.value);
    if (pendingLeave.status === 'fulfilled') this.pendingLeaveCount.set(pendingLeave.value.length);
    if (jobPostings.status === 'fulfilled') this.jobPostings.set(jobPostings.value);
    if (allLeave.status === 'fulfilled') this.allLeave.set(allLeave.value);
    if (trainings.status === 'fulfilled') this.trainings.set(trainings.value);
    this.loading.set(false);

    this.loadApplicationsByStage();
    this.loadWeeklyAttendance();
  }

  private async loadApplicationsByStage(): Promise<void> {
    const postings = this.jobPostings();
    if (postings.length === 0) return;

    const applicationLists = await Promise.all(
      postings.map((p) => this.recruitmentService.getApplications(p.id).catch(() => [])),
    );
    const counts: Record<string, number> = {};
    for (const list of applicationLists) {
      for (const application of list) {
        counts[application.stage] = (counts[application.stage] ?? 0) + 1;
      }
    }
    this.applicationsByStage.set(counts);
  }

  private async loadWeeklyAttendance(): Promise<void> {
    this.weeklyAttendanceLoading.set(true);
    try {
      const monday = mondayOfThisWeek();
      const isoDates = Array.from({ length: 7 }, (_, i) => {
        const d = new Date(monday);
        d.setDate(monday.getDate() + i);
        return toIso(d);
      });

      const dayRecords = await Promise.all(
        isoDates.map((iso) => this.attendanceAdminService.getForDate(iso).catch(() => [] as AttendanceRecordAdmin[])),
      );
      const maxPresent = Math.max(1, ...dayRecords.map((records) => records.length));

      this.weeklyAttendance.set(
        dayRecords.map((records, i) => {
          const late = records.filter((r) => r.lateByMinutes !== null).length;
          return {
            label: WEEKDAY_LABELS[i],
            present: records.length - late,
            late,
            pct: Math.round((records.length / maxPresent) * 100),
          };
        }),
      );
    } finally {
      this.weeklyAttendanceLoading.set(false);
    }
  }

  async exportLeaveLiability(): Promise<void> {
    this.downloadingLeaveLiability.set(true);
    try {
      await this.reportsService.downloadLeaveLiabilityCsv(this.currentYear, `Leave-Liability-${this.currentYear}.csv`);
    } catch {
      this.toast.error('Could not download the leave liability report.');
    } finally {
      this.downloadingLeaveLiability.set(false);
    }
  }

  sourceLabel(source: string): string {
    return SOURCE_LABELS[source] ?? source;
  }

  hireRate(summary: ApplicationSourceSummary): number {
    return summary.totalApplications === 0 ? 0 : Math.round((summary.hiredCount / summary.totalApplications) * 100);
  }

  private lastNMonths(n: number): { key: string; label: string }[] {
    const result: { key: string; label: string }[] = [];
    const now = new Date();
    for (let i = n - 1; i >= 0; i--) {
      const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
      const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
      result.push({ key, label: d.toLocaleString('default', { month: 'short', year: i >= 12 ? '2-digit' : undefined }) });
    }
    return result;
  }
}
