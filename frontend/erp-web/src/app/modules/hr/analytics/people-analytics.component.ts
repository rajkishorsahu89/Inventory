import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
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
    CurrencyPipe, BaseChartDirective,
    CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './people-analytics.component.html',
})
export class PeopleAnalyticsComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);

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
