import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { SalaryStructure, SalaryStructureService } from '../salary-structures/salary-structure.service';

function formatInr(n: number): string {
  if (n >= 100_000) return `₹${(n / 100_000).toFixed(1)}L`;
  if (n >= 1_000) return `₹${(n / 1_000).toFixed(0)}K`;
  return `₹${n}`;
}

interface DeptSummary {
  department: string;
  count: number;
  avg: number;
  min: number;
  max: number;
  pct: number;
}

const RANGE_LABELS = ['<20K', '20–40K', '40–60K', '60–80K', '80K–1L', '>1L'];
const RANGE_LIMITS = [20_000, 40_000, 60_000, 80_000, 100_000, Infinity];

@Component({
  selector: 'app-compensation-overview',
  standalone: true,
  imports: [
    CurrencyPipe,
    BaseChartDirective,
    ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './compensation-overview.component.html',
})
export class CompensationOverviewComponent implements OnInit {
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly employeeService = inject(EmployeeService);

  loading = signal(true);
  structures = signal<SalaryStructure[]>([]);
  employees = signal<Employee[]>([]);

  private readonly empMap = computed(() =>
    new Map(this.employees().map((e) => [e.id, e])),
  );

  readonly activeStructures = computed(() => {
    const map = this.empMap();
    return this.structures().filter((s) => {
      const e = map.get(s.employeeId);
      return e?.status === 'Active';
    });
  });

  readonly coveredCount = computed(() => this.activeStructures().length);
  readonly activeCount = computed(() => this.employees().filter((e) => e.status === 'Active').length);
  readonly coveragePercent = computed(() =>
    this.activeCount() === 0 ? 0 : Math.round((this.coveredCount() / this.activeCount()) * 100),
  );

  readonly avgGross = computed(() => {
    const s = this.activeStructures();
    return s.length === 0 ? 0 : Math.round(s.reduce((sum, r) => sum + r.gross, 0) / s.length);
  });

  readonly medianGross = computed(() => {
    const sorted = [...this.activeStructures().map((s) => s.gross)].sort((a, b) => a - b);
    if (sorted.length === 0) return 0;
    const mid = Math.floor(sorted.length / 2);
    return sorted.length % 2 === 0 ? Math.round((sorted[mid - 1] + sorted[mid]) / 2) : sorted[mid];
  });

  readonly totalMonthlyPayroll = computed(() =>
    this.activeStructures().reduce((sum, s) => sum + s.gross, 0),
  );

  readonly topEarners = computed(() =>
    [...this.activeStructures()]
      .sort((a, b) => b.gross - a.gross)
      .slice(0, 10)
      .map((s) => {
        const e = this.empMap().get(s.employeeId);
        return {
          name: e ? `${e.firstName} ${e.lastName}` : s.employeeId,
          department: e?.departmentName ?? '—',
          designation: e?.designationName ?? '—',
          gross: s.gross,
        };
      }),
  );

  readonly deptSummaries = computed<DeptSummary[]>(() => {
    const map = new Map<string, number[]>();
    for (const s of this.activeStructures()) {
      const dept = this.empMap().get(s.employeeId)?.departmentName ?? 'Unassigned';
      if (!map.has(dept)) map.set(dept, []);
      map.get(dept)!.push(s.gross);
    }
    const maxAvg = Math.max(1, ...[...map.values()].map((vals) => vals.reduce((a, b) => a + b, 0) / vals.length));
    return [...map.entries()]
      .map(([department, vals]) => {
        const avg = Math.round(vals.reduce((a, b) => a + b, 0) / vals.length);
        return {
          department,
          count: vals.length,
          avg,
          min: Math.min(...vals),
          max: Math.max(...vals),
          pct: Math.round((avg / maxAvg) * 100),
        };
      })
      .sort((a, b) => b.avg - a.avg);
  });

  readonly rangeChartData = computed<ChartData<'bar'>>(() => {
    const counts = new Array<number>(RANGE_LIMITS.length).fill(0);
    for (const s of this.activeStructures()) {
      const i = RANGE_LIMITS.findIndex((limit) => s.gross < limit);
      if (i >= 0) counts[i]++;
    }
    return {
      labels: RANGE_LABELS,
      datasets: [{
        label: 'Employees',
        data: counts,
        backgroundColor: '#4f46e5',
        borderRadius: 6,
        maxBarThickness: 52,
      }],
    };
  });

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false } },
      y: { ticks: { precision: 0, stepSize: 1 }, grid: { color: 'rgba(148,152,176,0.15)' } },
    },
  };

  readonly formatInr = formatInr;

  async ngOnInit(): Promise<void> {
    const [structures, employees] = await Promise.allSettled([
      this.salaryStructureService.getAll(),
      this.employeeService.getAll(),
    ]);
    if (structures.status === 'fulfilled') this.structures.set(structures.value);
    if (employees.status === 'fulfilled') this.employees.set(employees.value);
    this.loading.set(false);
  }
}
