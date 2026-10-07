import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { EsiProfile, EsiProfileService } from './esi-profile.service';
import { InsuranceEnrollment, InsurancePlan, InsurancePlanService } from './insurance-plan.service';
import { PfProfile, PfProfileService } from './pf-profile.service';

const TYPE_COLORS: Record<string, string> = {
  Health: '#4f46e5',
  Life: '#16a34a',
  Accident: '#d97706',
};

const TYPE_ICONS: Record<string, IconName> = {
  Health: 'shield-check',
  Life: 'user-circle',
  Accident: 'alert-circle',
};

function formatInr(amount: number): string {
  if (amount >= 1_00_00_000) {
    const v = amount / 1_00_00_000;
    return `₹${v % 1 === 0 ? v.toFixed(0) : v.toFixed(1)}Cr`;
  }
  if (amount >= 1_00_000) {
    const v = amount / 1_00_000;
    return `₹${v % 1 === 0 ? v.toFixed(0) : v.toFixed(1)}L`;
  }
  if (amount >= 1_000) {
    const v = amount / 1_000;
    return `₹${v % 1 === 0 ? v.toFixed(0) : v.toFixed(1)}K`;
  }
  return `₹${amount}`;
}

interface PlanRow {
  plan: InsurancePlan;
  enrolledCount: number;
  monthlyTotal: number;
}

@Component({
  selector: 'app-benefits-dashboard',
  standalone: true,
  imports: [
    CurrencyPipe, DecimalPipe, RouterLink,
    BadgeComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './benefits-dashboard.component.html',
})
export class BenefitsDashboardComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly pfService = inject(PfProfileService);
  private readonly esiService = inject(EsiProfileService);
  private readonly insuranceService = inject(InsurancePlanService);

  loading = signal(true);
  employees = signal<Employee[]>([]);
  pfProfiles = signal<PfProfile[]>([]);
  esiProfiles = signal<EsiProfile[]>([]);
  insurancePlans = signal<InsurancePlan[]>([]);
  enrollments = signal<InsuranceEnrollment[]>([]);

  readonly formatInr = formatInr;
  readonly typeIcons: Record<string, IconName> = TYPE_ICONS;

  readonly activeEmployeeCount = computed(
    () => this.employees().filter((e) => e.status === 'Active').length,
  );

  readonly pfEnrolled = computed(
    () => this.pfProfiles().filter((p) => p.pfApplicable && !p.effectiveTo),
  );
  readonly esiEnrolled = computed(
    () => this.esiProfiles().filter((p) => p.esiApplicable && !p.effectiveTo),
  );
  readonly activeEnrollments = computed(
    () => this.enrollments().filter((e) => e.status === 'Active'),
  );

  readonly pfCoveragePct = computed(() => {
    const total = this.activeEmployeeCount();
    return total > 0 ? Math.round((this.pfEnrolled().length / total) * 100) : 0;
  });
  readonly esiCoveragePct = computed(() => {
    const total = this.activeEmployeeCount();
    return total > 0 ? Math.round((this.esiEnrolled().length / total) * 100) : 0;
  });

  readonly insuranceCoveragePct = computed(() => {
    const total = this.activeEmployeeCount();
    return total > 0 ? Math.round((this.activeEnrollments().length / total) * 100) : 0;
  });

  readonly totalMonthlyPremium = computed(() =>
    this.activeEnrollments().reduce((sum, e) => sum + e.monthlyPremium, 0),
  );

  readonly planRows = computed<PlanRow[]>(() => {
    const active = this.activeEnrollments();
    return this.insurancePlans()
      .filter((p) => p.isActive)
      .map((plan) => {
        const planEnrollments = active.filter((e) => e.planId === plan.id);
        return {
          plan,
          enrolledCount: planEnrollments.length,
          monthlyTotal: planEnrollments.reduce((sum, e) => sum + e.monthlyPremium, 0),
        };
      })
      .sort((a, b) => b.enrolledCount - a.enrolledCount);
  });

  readonly enrollmentsByType = computed(() => {
    const counts = new Map<string, number>();
    for (const e of this.activeEnrollments()) {
      counts.set(e.planType, (counts.get(e.planType) ?? 0) + 1);
    }
    return counts;
  });

  readonly insuranceTypeChartData = computed<ChartData<'doughnut'>>(() => {
    const types = ['Health', 'Life', 'Accident'];
    const counts = types.map((t) => this.enrollmentsByType().get(t) ?? 0);
    return {
      labels: types,
      datasets: [{
        data: counts,
        backgroundColor: types.map((t) => TYPE_COLORS[t]),
        borderWidth: 0,
        hoverOffset: 6,
      }],
    };
  });

  readonly insuranceTypeChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } },
    },
  };

  readonly hasInsuranceData = computed(() => this.activeEnrollments().length > 0);

  async ngOnInit(): Promise<void> {
    const [employees, pfProfiles, esiProfiles, insurancePlans, enrollments] = await Promise.all([
      this.employeeService.getAll(),
      this.pfService.getAll(),
      this.esiService.getAll(),
      this.insuranceService.getAll(),
      this.insuranceService.getAllEnrollments(),
    ]);
    this.employees.set(employees);
    this.pfProfiles.set(pfProfiles);
    this.esiProfiles.set(esiProfiles);
    this.insurancePlans.set(insurancePlans);
    this.enrollments.set(enrollments);
    this.loading.set(false);
  }
}
