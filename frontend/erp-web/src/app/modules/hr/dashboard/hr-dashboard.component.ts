import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AvatarComponent } from '../../../shared/components/avatar.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { AttendanceAdminService, AttendanceRecordAdmin, AttendanceSummary } from '../attendance/attendance-admin.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { EmployeeCaseService } from '../employee-cases/employee-case.service';
import { LeaveAdminService, LeaveRequestAdmin } from '../leave/leave-admin.service';
import { JobPosting, RecruitmentService } from '../recruitment/recruitment.service';
import { Survey, SurveyService } from '../surveys/survey.service';

// Same tone order as the stat cards above (primary, success, warning, accent) so
// a status name always lands on the same color whichever chart it shows up in.
const CHART_PALETTE = ['#4f46e5', '#16a34a', '#d97706', '#7c3aed', '#0ea5e9', '#db2777'];

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-hr-dashboard',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, RouterLink, AvatarComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './hr-dashboard.component.html',
})
export class HrDashboardComponent implements OnInit {
  protected readonly employeeService = inject(EmployeeService);
  private readonly attendanceAdminService = inject(AttendanceAdminService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly caseService = inject(EmployeeCaseService);
  private readonly recruitmentService = inject(RecruitmentService);
  private readonly surveyService = inject(SurveyService);

  readonly breadcrumbs = [{ label: 'HR' }];
  loading = signal(true);

  employees = signal<Employee[]>([]);
  attendanceSummary = signal<AttendanceSummary | null>(null);
  attendanceRatePct = computed(() => this.attendanceSummary()?.attendanceRatePercent ?? null);
  attendanceTodayRecords = signal<AttendanceRecordAdmin[]>([]);
  checkedInToday = signal(0);
  pendingLeave = signal<LeaveRequestAdmin[]>([]);
  jobPostings = signal<JobPosting[]>([]);
  surveys = signal<Survey[]>([]);

  // Hidden entirely (not shown as zero) for a viewer without EmployeeCase.View —
  // same defensive pattern as employee-detail.component's casesAvailable.
  casesAvailable = signal(true);
  openCasesCount = signal(0);

  totalEmployees = computed(() => this.employees().length);
  activeEmployees = computed(() => this.employees().filter((e) => e.status === 'Active').length);
  onLeaveToday = computed(() => this.employees().filter((e) => e.status === 'OnLeave').length);

  openPostings = computed(() => this.jobPostings().filter((p) => p.status === 'Open'));
  openApplicantCount = computed(() => this.openPostings().reduce((sum, p) => sum + p.applicationCount, 0));

  activeSurveys = computed(() => this.surveys().filter((s) => s.status === 'Published'));

  // Today's attendance detail computeds
  readonly lateToday = computed(() => this.attendanceTodayRecords().filter((r) => (r.lateByMinutes ?? 0) > 0));
  readonly stillWorkingToday = computed(() => this.attendanceTodayRecords().filter((r) => r.checkOutAt === null));
  readonly checkedOutToday = computed(() => this.attendanceTodayRecords().filter((r) => r.checkOutAt !== null));
  readonly absentToday = computed(() => Math.max(0, this.activeEmployees() - this.checkedInToday()));

  readonly attendanceBySourceChartData = computed<ChartData<'doughnut'>>(() => {
    const counts = new Map<string, number>();
    for (const r of this.attendanceTodayRecords()) {
      const src = r.source || 'Unknown';
      counts.set(src, (counts.get(src) ?? 0) + 1);
    }
    const SOURCE_COLORS: Record<string, string> = { Web: '#4f46e5', Mobile: '#16a34a', Biometric: '#d97706' };
    const entries = [...counts.entries()];
    return {
      labels: entries.map(([src]) => src),
      datasets: [{
        data: entries.map(([, n]) => n),
        backgroundColor: entries.map(([src]) => SOURCE_COLORS[src] ?? '#9498b0'),
        borderWidth: 0,
        hoverOffset: 6,
      }],
    };
  });

  readonly hasAttendanceSourceData = computed(() => this.attendanceTodayRecords().length > 0);

  readonly attendanceSourceChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  recentJoiners = computed(() =>
    [...this.employees()]
      .sort((a, b) => (a.dateOfJoining < b.dateOfJoining ? 1 : -1))
      .slice(0, 5),
  );

  upcomingBirthdays = computed(() => this.upcomingEvents(this.employees(), 'dateOfBirth'));
  upcomingAnniversaries = computed(() => this.upcomingEvents(this.employees(), 'dateOfJoining'));

  // Probation ending in next 30 days
  readonly probationEndingSoon = computed(() => {
    const today = new Date(); today.setHours(0, 0, 0, 0);
    const cutoff = new Date(today); cutoff.setDate(cutoff.getDate() + 30);
    return this.employees()
      .filter((e) => e.status === 'Active' && e.probationEndDate && !e.confirmedAt)
      .map((e) => {
        const end = new Date(e.probationEndDate!);
        const daysLeft = Math.ceil((end.getTime() - today.getTime()) / 86_400_000);
        return { employee: e, endDate: end, daysLeft };
      })
      .filter(({ daysLeft }) => daysLeft >= 0 && daysLeft <= 30)
      .sort((a, b) => a.daysLeft - b.daysLeft);
  });

  // Headcount trend: joiners per month for last 6 months
  readonly headcountTrendChartData = computed<ChartData<'bar'>>(() => {
    const now = new Date();
    const months: { label: string; key: string }[] = [];
    for (let i = 5; i >= 0; i--) {
      const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
      months.push({
        key: `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`,
        label: d.toLocaleString('default', { month: 'short' }) + ' ' + d.getFullYear(),
      });
    }
    const counts = new Map(months.map((m) => [m.key, 0]));
    for (const e of this.employees()) {
      const key = e.dateOfJoining.slice(0, 7);
      if (counts.has(key)) counts.set(key, (counts.get(key) ?? 0) + 1);
    }
    return {
      labels: months.map((m) => m.label),
      datasets: [{
        label: 'New joiners',
        data: months.map((m) => counts.get(m.key) ?? 0),
        backgroundColor: '#4f46e5',
        borderRadius: 6,
        maxBarThickness: 40,
      }],
    };
  });

  readonly headcountTrendChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false }, tooltip: { callbacks: { label: (ctx) => ` ${ctx.parsed.y} joined` } } },
    scales: {
      y: { ticks: { stepSize: 1, precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

  // Department-wise attendance today
  readonly deptAttendanceToday = computed(() => {
    const checkedInIds = new Set(this.attendanceTodayRecords().map((r) => r.employeeId));
    const deptMap = new Map<string, { present: number; total: number }>();
    for (const e of this.employees()) {
      if (e.status !== 'Active') continue;
      const dept = e.departmentName ?? 'Unassigned';
      const row = deptMap.get(dept) ?? { present: 0, total: 0 };
      row.total++;
      if (checkedInIds.has(e.id)) row.present++;
      deptMap.set(dept, row);
    }
    return [...deptMap.entries()]
      .map(([dept, { present, total }]) => ({ dept, present, total, pct: Math.round((present / total) * 100) }))
      .sort((a, b) => b.total - a.total)
      .slice(0, 8);
  });

  readonly hasWorkforceData = computed(() => this.employees().length > 0);
  readonly hasPipelineData = computed(() => this.openPostings().some((p) => p.applicationCount > 0));

  // Every real Employee.status value, not just the three surfaced as stat cards —
  // a status this dashboard doesn't have its own tile for (e.g. Terminated) still
  // shows up here rather than silently vanishing from the total.
  workforceChartType = signal<'doughnut' | 'pie'>('doughnut');
  deptChartType = signal<'doughnut' | 'pie'>('doughnut');
  leaveChartType = signal<'doughnut' | 'pie'>('pie');

  readonly hasDeptChartData = computed(() => this.employees().some((e) => e.status === 'Active'));
  readonly hasLeaveData = computed(() => this.pendingLeave().length > 0);

  readonly deptChartData = computed<ChartData<'doughnut'>>(() => {
    const counts = new Map<string, number>();
    for (const e of this.employees()) {
      if (e.status !== 'Active') continue;
      const dept = e.departmentName ?? 'Unassigned';
      counts.set(dept, (counts.get(dept) ?? 0) + 1);
    }
    const entries = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: entries.map(([dept]) => dept),
      datasets: [{ data: entries.map(([, n]) => n), backgroundColor: entries.map((_, i) => CHART_PALETTE[i % CHART_PALETTE.length]), borderWidth: 0, hoverOffset: 6 }],
    };
  });

  readonly pendingLeaveByTypeChartData = computed<ChartData<'doughnut'>>(() => {
    const counts = new Map<string, number>();
    for (const req of this.pendingLeave()) counts.set(req.leaveType, (counts.get(req.leaveType) ?? 0) + 1);
    const entries = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: entries.map(([type]) => type),
      datasets: [{ data: entries.map(([, n]) => n), backgroundColor: entries.map((_, i) => CHART_PALETTE[i % CHART_PALETTE.length]), borderWidth: 0, hoverOffset: 6 }],
    };
  });

  readonly workforceChartOptions = computed<ChartConfiguration<'doughnut'>['options']>(() => ({
    responsive: true, maintainAspectRatio: false,
    cutout: this.workforceChartType() === 'doughnut' ? '68%' : 0,
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  }));

  readonly deptChartOptions = computed<ChartConfiguration<'doughnut'>['options']>(() => ({
    responsive: true, maintainAspectRatio: false,
    cutout: this.deptChartType() === 'doughnut' ? '68%' : 0,
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  }));

  readonly leaveChartOptions = computed<ChartConfiguration<'doughnut'>['options']>(() => ({
    responsive: true, maintainAspectRatio: false,
    cutout: this.leaveChartType() === 'doughnut' ? '68%' : 0,
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  }));

  readonly workforceStatusChartData = computed<ChartData<'doughnut'>>(() => {
    const counts = new Map<string, number>();
    for (const employee of this.employees()) {
      counts.set(employee.status, (counts.get(employee.status) ?? 0) + 1);
    }
    const entries = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: entries.map(([status]) => status),
      datasets: [{
        data: entries.map(([, count]) => count),
        backgroundColor: entries.map((_, i) => CHART_PALETTE[i % CHART_PALETTE.length]),
        borderWidth: 0,
        hoverOffset: 6,
      }],
    };
  });

  // Top 6 open postings by applicant count — a growing recruitment pipeline can
  // have far more open postings than fit on a bar chart's x-axis legibly.
  readonly pipelineChartData = computed<ChartData<'bar'>>(() => {
    const postings = [...this.openPostings()].sort((a, b) => b.applicationCount - a.applicationCount).slice(0, 6);
    return {
      labels: postings.map((p) => p.title),
      datasets: [{
        label: 'Applicants',
        data: postings.map((p) => p.applicationCount),
        backgroundColor: CHART_PALETTE[0],
        borderRadius: 6,
        maxBarThickness: 36,
      }],
    };
  });

  private upcomingEvents(employees: Employee[], field: 'dateOfBirth' | 'dateOfJoining', days = 14): { employee: Employee; date: Date; yearsCount: number }[] {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const end = new Date(today);
    end.setDate(end.getDate() + days);

    return employees
      .filter((e) => e.status === 'Active' && e[field])
      .map((e) => {
        const raw = new Date(e[field] as string);
        const thisYearDate = new Date(today.getFullYear(), raw.getMonth(), raw.getDate());
        const upcoming = thisYearDate >= today ? thisYearDate : new Date(today.getFullYear() + 1, raw.getMonth(), raw.getDate());
        const yearsCount = upcoming.getFullYear() - raw.getFullYear();
        return { employee: e, date: upcoming, yearsCount };
      })
      .filter(({ date }) => date >= today && date < end)
      .sort((a, b) => a.date.getTime() - b.date.getTime());
  }

  readonly barChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    indexAxis: 'y',
    plugins: { legend: { display: false } },
    scales: {
      x: { ticks: { precision: 0 }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
      y: { grid: { display: false } },
    },
  };

  async ngOnInit(): Promise<void> {
    const now = new Date();
    const [employees, attendanceToday, pendingLeave, jobPostings, surveys, summary] = await Promise.allSettled([
      this.employeeService.getAll(),
      this.attendanceAdminService.getForDate(todayIso()),
      this.leaveAdminService.getPending(),
      this.recruitmentService.getJobPostings(),
      this.surveyService.getAll(),
      this.attendanceAdminService.getSummary(now.getFullYear(), now.getMonth() + 1),
    ]);

    if (employees.status === 'fulfilled') this.employees.set(employees.value);
    if (attendanceToday.status === 'fulfilled') {
      this.attendanceTodayRecords.set(attendanceToday.value);
      this.checkedInToday.set(attendanceToday.value.length);
    }
    if (pendingLeave.status === 'fulfilled') this.pendingLeave.set(pendingLeave.value);
    if (jobPostings.status === 'fulfilled') this.jobPostings.set(jobPostings.value);
    if (surveys.status === 'fulfilled') this.surveys.set(surveys.value);
    if (summary.status === 'fulfilled') this.attendanceSummary.set(summary.value);

    try {
      const cases = await this.caseService.getAll();
      this.openCasesCount.set(cases.filter((c) => c.status === 'Open').length);
    } catch {
      this.casesAvailable.set(false);
    }

    this.loading.set(false);
  }
}
