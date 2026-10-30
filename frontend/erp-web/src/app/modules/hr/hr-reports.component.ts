import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { AiSummarizeButtonComponent } from '../../shared/components/ai-summarize-button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Employee, EmployeeService } from './employees/employee.service';
import { LeaveAdminService, LeaveRequestAdmin } from './leave/leave-admin.service';

const PALETTE = ['#4f46e5', '#16a34a', '#d97706', '#7c3aed', '#0ea5e9', '#db2777', '#9498b0'];

function daysBetween(start: string, end: string): number {
  const ms = new Date(end).getTime() - new Date(start).getTime();
  return Math.max(1, Math.round(ms / 86_400_000) + 1);
}

@Component({
  selector: 'app-hr-reports',
  standalone: true,
  imports: [
    DatePipe, BaseChartDirective,
    AiReportPanelComponent, AiSummarizeButtonComponent,
    BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './hr-reports.component.html',
})
export class HrReportsComponent implements OnInit {
  private readonly empSvc = inject(EmployeeService);
  private readonly leaveSvc = inject(LeaveAdminService);
  private readonly aiFeature = inject(AiFeatureService);

  readonly breadcrumbs = [
    { label: 'HR', routerLink: '/hr/dashboard' },
    { label: 'Reports' },
  ];

  loading = signal(true);
  employees = signal<Employee[]>([]);
  leaves = signal<LeaveRequestAdmin[]>([]);
  showAiPanel = signal(false);

  readonly aiEnabled = computed(() => this.aiFeature.isModuleEnabled('hr'));

  // ── KPIs ──────────────────────────────────────────────────────────────────
  readonly totalEmployees = computed(() => this.employees().length);
  readonly activeEmployees = computed(() => this.employees().filter((e) => e.status === 'Active').length);

  readonly joiningsThisMonth = computed(() => {
    const now = new Date();
    const y = now.getFullYear();
    const m = now.getMonth();
    return this.employees().filter((e) => {
      if (!e.dateOfJoining) return false;
      const d = new Date(e.dateOfJoining);
      return d.getFullYear() === y && d.getMonth() === m;
    }).length;
  });

  readonly pendingLeaves = computed(() => this.leaves().filter((l) => l.status === 'Pending').length);

  // ── Table data ─────────────────────────────────────────────────────────────
  readonly recentJoinings = computed(() => {
    const cutoff = Date.now() - 30 * 86_400_000;
    return this.employees()
      .filter((e) => e.dateOfJoining && new Date(e.dateOfJoining).getTime() >= cutoff)
      .sort((a, b) => new Date(b.dateOfJoining!).getTime() - new Date(a.dateOfJoining!).getTime())
      .slice(0, 20);
  });

  readonly pendingLeaveList = computed(() =>
    this.leaves().filter((l) => l.status === 'Pending').slice(0, 20),
  );

  // ── Dept bar chart ─────────────────────────────────────────────────────────
  readonly deptChartData = computed<ChartData<'bar'>>(() => {
    const map = new Map<string, number>();
    for (const e of this.employees().filter((e) => e.status === 'Active')) {
      const dept = e.departmentName ?? 'Unassigned';
      map.set(dept, (map.get(dept) ?? 0) + 1);
    }
    const sorted = [...map.entries()].sort((a, b) => b[1] - a[1]).slice(0, 10);
    return {
      labels: sorted.map(([dept]) => dept),
      datasets: [{
        label: 'Employees',
        data: sorted.map(([, count]) => count),
        backgroundColor: sorted.map((_, i) => PALETTE[i % PALETTE.length]),
        borderRadius: 4,
        maxBarThickness: 28,
      }],
    };
  });

  readonly deptBarOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    indexAxis: 'y',
    plugins: {
      legend: { display: false },
      tooltip: { callbacks: { label: (ctx) => ` ${ctx.parsed.x} employees` } },
    },
    scales: {
      x: { grid: { color: 'rgba(148,152,176,0.15)' }, ticks: { stepSize: 1 } },
      y: { grid: { display: false } },
    },
  };

  // ── Leave status doughnut ──────────────────────────────────────────────────
  readonly leaveStatusChartData = computed<ChartData<'doughnut'>>(() => {
    const statuses = ['Pending', 'Approved', 'Rejected', 'Cancelled'];
    const colors = ['#d97706', '#16a34a', '#ef4444', '#9498b0'];
    const counts = statuses.map((s) => this.leaves().filter((l) => l.status === s).length);
    return {
      labels: statuses,
      datasets: [{ data: counts, backgroundColor: colors, borderWidth: 0, hoverOffset: 6 }],
    };
  });

  readonly leaveStatusOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '65%',
    plugins: {
      legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } },
    },
  };

  // ── AI context ────────────────────────────────────────────────────────────
  readonly aiContext = computed(() => {
    const deptMap = new Map<string, number>();
    for (const e of this.employees().filter((e) => e.status === 'Active')) {
      const dept = e.departmentName ?? 'Unassigned';
      deptMap.set(dept, (deptMap.get(dept) ?? 0) + 1);
    }
    const topDepts = [...deptMap.entries()].sort((a, b) => b[1] - a[1]).slice(0, 5);
    return {
      totalEmployees: this.totalEmployees(),
      active: this.activeEmployees(),
      joiningsThisMonth: this.joiningsThisMonth(),
      pendingLeaves: this.pendingLeaves(),
      departments: Object.fromEntries(topDepts),
    };
  });

  // ── Helpers ───────────────────────────────────────────────────────────────
  leaveDays(l: LeaveRequestAdmin): number {
    return daysBetween(l.startDate, l.endDate);
  }

  leaveStatusTone(status: string): BadgeTone {
    if (status === 'Approved') return 'success';
    if (status === 'Pending') return 'warning';
    if (status === 'Rejected') return 'danger';
    return 'neutral';
  }

  async ngOnInit(): Promise<void> {
    const [emps, leaves] = await Promise.allSettled([
      this.empSvc.getAll(),
      this.leaveSvc.getAll(),
    ]);
    if (emps.status === 'fulfilled') this.employees.set(emps.value);
    if (leaves.status === 'fulfilled') this.leaves.set(leaves.value);
    this.loading.set(false);
  }
}
