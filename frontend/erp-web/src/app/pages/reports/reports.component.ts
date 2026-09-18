import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Employee, EmployeeService } from '../../modules/hr/employees/employee.service';
import { ApplicationSourceSummary, RecruitmentService } from '../../modules/hr/recruitment/recruitment.service';
import { PayrollRunService, PayrollRunSummary } from '../../modules/payroll/runs/payroll-run.service';
import { AttendanceSummary, ReportsService } from './reports.service';

interface MonthlyBar {
  label: string;
  value: number;
  pct: number;
}

const SOURCE_LABELS: Record<string, string> = {
  CareerSite: 'Career site',
  Referral: 'Referral',
  JobBoard: 'Job board',
  Agency: 'Agency',
  SocialMedia: 'Social media',
  Other: 'Other',
};

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [CurrencyPipe, CardComponent, EmptyStateComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './reports.component.html',
})
export class ReportsComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly reportsService = inject(ReportsService);
  private readonly recruitmentService = inject(RecruitmentService);

  loading = signal(true);
  employees = signal<Employee[]>([]);
  payrollRuns = signal<PayrollRunSummary[]>([]);
  attendanceSummary = signal<AttendanceSummary | null>(null);
  sourceSummary = signal<ApplicationSourceSummary[]>([]);

  totalEmployees = computed(() => this.employees().length);
  activeEmployees = computed(() => this.employees().filter((e) => e.status === 'Active').length);
  offboardedEmployees = computed(() => this.employees().filter((e) => e.status === 'Offboarded').length);

  // Grouped client-side from DateOfJoining — there's no historical headcount
  // snapshot to draw a true "headcount over time" line, so this is framed as
  // hiring volume, which the data actually supports.
  hiresByMonth = computed<MonthlyBar[]>(() => {
    const months = this.lastNMonths(6);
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

  async ngOnInit(): Promise<void> {
    const now = new Date();
    const [employees, payrollRuns, attendanceSummary, sourceSummary] = await Promise.allSettled([
      this.employeeService.getAll(),
      this.payrollRunService.getAll(),
      this.reportsService.getAttendanceSummary(now.getFullYear(), now.getMonth() + 1),
      this.recruitmentService.getSourceSummary(),
    ]);

    if (employees.status === 'fulfilled') this.employees.set(employees.value);
    if (payrollRuns.status === 'fulfilled') this.payrollRuns.set(payrollRuns.value);
    if (attendanceSummary.status === 'fulfilled') this.attendanceSummary.set(attendanceSummary.value);
    if (sourceSummary.status === 'fulfilled') this.sourceSummary.set(sourceSummary.value);
    this.loading.set(false);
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
      result.push({ key, label: d.toLocaleString('default', { month: 'short' }) });
    }
    return result;
  }
}
