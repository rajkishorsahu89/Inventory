import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiFeatureService } from '../../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../../shared/components/ai-report-panel.component';
import { AiSummarizeButtonComponent } from '../../../shared/components/ai-summarize-button.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Employee, EmployeeService } from '../employees/employee.service';

const MONTH_SHORT = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

function last12Months(): { year: number; month: number; label: string }[] {
  const result = [];
  const d = new Date();
  for (let i = 11; i >= 0; i--) {
    const m = new Date(d.getFullYear(), d.getMonth() - i, 1);
    result.push({ year: m.getFullYear(), month: m.getMonth() + 1, label: `${MONTH_SHORT[m.getMonth()]} ${String(m.getFullYear()).slice(2)}` });
  }
  return result;
}

@Component({
  selector: 'app-people-analytics',
  standalone: true,
  imports: [
    BaseChartDirective,
    AiReportPanelComponent, AiSummarizeButtonComponent,
    ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './people-analytics.component.html',
})
export class PeopleAnalyticsComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);

  private readonly aiFeature = inject(AiFeatureService);
  readonly aiEnabled = computed(() => this.aiFeature.isModuleEnabled('hr'));
  showAiPanel = signal(false);

  loading = signal(true);
  employees = signal<Employee[]>([]);

  readonly active = computed(() => this.employees().filter(e => e.status === 'Active'));
  readonly totalCount = computed(() => this.employees().length);
  readonly activeCount = computed(() => this.active().length);

  readonly newHires30d = computed(() => {
    const cutoff = new Date(Date.now() - 30 * 86400_000).toISOString().slice(0, 10);
    return this.active().filter(e => e.dateOfJoining >= cutoff).length;
  });

  readonly attritionCount = computed(() => this.employees().filter(e => e.status !== 'Active').length);

  readonly attritionRate = computed(() => {
    const total = this.totalCount();
    return total === 0 ? 0 : Math.round((this.attritionCount() / total) * 100);
  });

  readonly tenureDistribution = computed(() => {
    const now = Date.now();
    const buckets = [
      { label: '< 1 yr', min: 0, max: 1 },
      { label: '1–2 yrs', min: 1, max: 2 },
      { label: '2–5 yrs', min: 2, max: 5 },
      { label: '5–10 yrs', min: 5, max: 10 },
      { label: '10+ yrs', min: 10, max: Infinity },
    ];
    const total = this.activeCount() || 1;
    return buckets.map(b => {
      const count = this.active().filter(e => {
        const yrs = (now - new Date(e.dateOfJoining).getTime()) / (1000 * 60 * 60 * 24 * 365.25);
        return yrs >= b.min && yrs < b.max;
      }).length;
      return { label: b.label, count, pct: Math.round((count / total) * 100) };
    }).filter(b => b.count > 0);
  });

  readonly designationBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const e of this.active()) {
      const d = e.designationName ?? 'Unassigned';
      map.set(d, (map.get(d) ?? 0) + 1);
    }
    const total = this.activeCount() || 1;
    return [...map.entries()]
      .sort((a, b) => b[1] - a[1])
      .slice(0, 8)
      .map(([name, count]) => ({ name, count, pct: Math.round((count / total) * 100) }));
  });

  readonly aiContext = computed(() => ({
    totalHeadcount: this.totalCount(),
    active: this.activeCount(),
    attritionCount: this.attritionCount(),
    attritionRate: this.attritionRate(),
    newHires30d: this.newHires30d(),
    topDepartments: this.deptBreakdown().slice(0, 5).map(([dept, count]) => ({ dept, count })),
    genderBreakdown: this.genderBreakdown().map(([gender, count]) => ({ gender, count })),
    tenureDistribution: this.tenureDistribution(),
    topDesignations: this.designationBreakdown().slice(0, 5),
  }));

  // Dept breakdown — top 10 by headcount
  readonly deptBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const e of this.active()) {
      const d = e.departmentName ?? 'Unassigned';
      map.set(d, (map.get(d) ?? 0) + 1);
    }
    return [...map.entries()].sort((a, b) => b[1] - a[1]).slice(0, 10);
  });

  readonly deptChartData = computed<ChartData<'bar'>>(() => ({
    labels: this.deptBreakdown().map(([d]) => d),
    datasets: [{
      label: 'Employees',
      data: this.deptBreakdown().map(([, c]) => c),
      backgroundColor: '#4f46e5',
      borderRadius: 5,
      maxBarThickness: 40,
    }],
  }));

  // Gender donut
  readonly genderBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const e of this.active()) {
      const g = e.gender ?? 'Not Specified';
      map.set(g, (map.get(g) ?? 0) + 1);
    }
    return [...map.entries()].sort((a, b) => b[1] - a[1]);
  });

  readonly genderChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: this.genderBreakdown().map(([g]) => g),
    datasets: [{
      data: this.genderBreakdown().map(([, c]) => c),
      backgroundColor: ['#4f46e5', '#ec4899', '#64748b', '#d97706'],
      borderWidth: 2,
      borderColor: 'transparent',
    }],
  }));

  // Joining trend — last 12 months
  readonly months = last12Months();

  readonly joiningTrend = computed(() => {
    const counts = new Array(12).fill(0);
    for (const e of this.employees()) {
      const doj = e.dateOfJoining;
      const idx = this.months.findIndex(m => {
        const [y, mo] = doj.split('-').map(Number);
        return y === m.year && mo === m.month;
      });
      if (idx >= 0) counts[idx]++;
    }
    return counts;
  });

  readonly joiningChartData = computed<ChartData<'bar'>>(() => ({
    labels: this.months.map(m => m.label),
    datasets: [{
      label: 'New hires',
      data: this.joiningTrend(),
      backgroundColor: '#10b981',
      borderRadius: 5,
      maxBarThickness: 32,
    }],
  }));

  // Branch breakdown
  readonly branchBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const e of this.active()) {
      const b = e.branchName ?? 'Unassigned';
      map.set(b, (map.get(b) ?? 0) + 1);
    }
    const total = this.activeCount() || 1;
    return [...map.entries()]
      .sort((a, b) => b[1] - a[1])
      .map(([name, count]) => ({ name, count, pct: Math.round((count / total) * 100) }));
  });

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false }, ticks: { maxRotation: 30 } },
      y: { ticks: { precision: 0, stepSize: 1 }, grid: { color: 'rgba(148,152,176,0.15)' } },
    },
  };

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 12, padding: 14, font: { size: 11 } } } },
  };

  async ngOnInit(): Promise<void> {
    try {
      this.employees.set(await this.employeeService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
