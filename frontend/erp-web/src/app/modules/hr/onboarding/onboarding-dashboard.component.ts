import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Employee, EmployeeService } from '../employees/employee.service';

const DEPT_PALETTE = ['#4f46e5', '#16a34a', '#d97706', '#7c3aed', '#0ea5e9', '#db2777', '#9498b0'];
const MONTH_PALETTE = '#4f46e5';

function parseDateOnly(value: string): Date {
  const [y, m, d] = value.split('-').map(Number);
  return new Date(y, m - 1, d);
}

@Component({
  selector: 'app-onboarding-dashboard',
  standalone: true,
  imports: [
    DatePipe, RouterLink,
    ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './onboarding-dashboard.component.html',
})
export class OnboardingDashboardComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);

  loading = signal(true);
  employees = signal<Employee[]>([]);

  readonly today = new Date();

  // Employees currently in onboarding = Probation status
  readonly inOnboarding = computed(() => this.employees().filter((e) => e.status === 'Probation'));

  // Joined within this calendar month
  readonly joinedThisMonth = computed(() => {
    const now = this.today;
    return this.employees().filter((e) => {
      const d = parseDateOnly(e.dateOfJoining);
      return d.getFullYear() === now.getFullYear() && d.getMonth() === now.getMonth();
    });
  });

  // Confirmation due within 14 days (probation ending soon, not yet confirmed)
  readonly confirmationDueSoon = computed(() => {
    const cutoff = new Date(this.today);
    cutoff.setDate(cutoff.getDate() + 14);
    return this.inOnboarding()
      .filter((e) => e.probationEndDate && !e.confirmedAt)
      .filter((e) => {
        const end = parseDateOnly(e.probationEndDate!);
        return end >= this.today && end <= cutoff;
      })
      .sort((a, b) => a.probationEndDate! < b.probationEndDate! ? -1 : 1);
  });

  // Probation period passed but employee still not confirmed
  readonly overdueConfirmations = computed(() =>
    this.inOnboarding().filter((e) => {
      if (!e.probationEndDate || e.confirmedAt) return false;
      return parseDateOnly(e.probationEndDate) < this.today;
    }).sort((a, b) => a.probationEndDate! < b.probationEndDate! ? -1 : 1),
  );

  // New joiners per month — last 6 months bar chart
  readonly joiningTrendChartData = computed<ChartData<'bar'>>(() => {
    const labels: string[] = [];
    const counts: number[] = [];
    for (let i = 5; i >= 0; i--) {
      const d = new Date(this.today.getFullYear(), this.today.getMonth() - i, 1);
      labels.push(d.toLocaleString('default', { month: 'short' }));
      counts.push(this.employees().filter((e) => {
        const j = parseDateOnly(e.dateOfJoining);
        return j.getFullYear() === d.getFullYear() && j.getMonth() === d.getMonth();
      }).length);
    }
    return {
      labels,
      datasets: [{
        label: 'New joiners',
        data: counts,
        backgroundColor: MONTH_PALETTE,
        borderRadius: 6,
        maxBarThickness: 40,
      }],
    };
  });

  readonly joiningTrendOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      y: { ticks: { stepSize: 1, precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

  // Department breakdown of employees in onboarding — doughnut
  readonly deptChartData = computed<ChartData<'doughnut'>>(() => {
    const counts = new Map<string, number>();
    for (const e of this.inOnboarding()) {
      const dept = e.departmentName ?? 'Unassigned';
      counts.set(dept, (counts.get(dept) ?? 0) + 1);
    }
    const entries = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: entries.map(([dept]) => dept),
      datasets: [{
        data: entries.map(([, n]) => n),
        backgroundColor: entries.map((_, i) => DEPT_PALETTE[i % DEPT_PALETTE.length]),
        borderWidth: 0, hoverOffset: 6,
      }],
    };
  });

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  readonly hasDeptData = computed(() => this.inOnboarding().length > 0);

  probationDaysLeft(e: Employee): number {
    if (!e.probationEndDate) return 0;
    const end = parseDateOnly(e.probationEndDate);
    return Math.ceil((end.getTime() - this.today.getTime()) / 86_400_000);
  }

  async ngOnInit(): Promise<void> {
    try {
      this.employees.set(await this.employeeService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
