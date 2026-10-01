import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { InsuranceEnrollment, InsurancePlanService } from './insurance-plan.service';

type StatusFilter = 'All' | 'Active' | 'Cancelled';

const TYPE_TONES: Record<string, BadgeTone> = {
  Health: 'primary',
  Life: 'success',
  Accident: 'warning',
};

const PAGE_SIZE = 20;

@Component({
  selector: 'app-insurance-enrollments',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, CardComponent, EmptyStateComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './insurance-enrollments.component.html',
})
export class InsuranceEnrollmentsComponent implements OnInit {
  private readonly planService = inject(InsurancePlanService);
  private readonly employeeService = inject(EmployeeService);

  readonly breadcrumbs = [{ label: 'Insurance Plans', routerLink: '/payroll/insurance-plans' }, { label: 'Enrollments' }];

  enrollments = signal<InsuranceEnrollment[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);

  search = signal('');
  statusFilter = signal<StatusFilter>('Active');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Active', label: 'Active' },
    { value: 'Cancelled', label: 'Cancelled' },
  ];

  filteredEnrollments = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.enrollments().filter((e) => {
      if (status !== 'All' && e.status !== status) return false;
      if (!term) return true;
      const haystack = `${this.employeeName(e.employeeId)} ${e.planName} ${e.planType}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sort = signal<SortState | null>({ key: 'enrolled', direction: 'desc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  sortedEnrollments = computed(() => {
    const state = this.sort();
    const list = [...this.filteredEnrollments()];
    if (!state) return list;

    const direction = state.direction === 'asc' ? 1 : -1;
    return list.sort((a, b) => {
      const left = this.sortValue(a, state.key);
      const right = this.sortValue(b, state.key);
      if (left < right) return -1 * direction;
      if (left > right) return 1 * direction;
      return 0;
    });
  });

  pagedEnrollments = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedEnrollments().slice(start, start + this.pageSize);
  });

  activeEnrollmentCount = computed(() => this.enrollments().filter((e) => e.status === 'Active').length);
  cancelledCount = computed(() => this.enrollments().filter((e) => e.status === 'Cancelled').length);
  totalMonthlyPremium = computed(() => this.enrollments().filter((e) => e.status === 'Active').reduce((s, e) => s + e.monthlyPremium, 0));

  constructor() {
    effect(() => {
      this.filteredEnrollments();
      this.page.set(1);
    });
  }

  private sortValue(enrollment: InsuranceEnrollment, key: string): string | number {
    switch (key) {
      case 'employee':
        return this.employeeName(enrollment.employeeId).toLowerCase();
      case 'plan':
        return enrollment.planName.toLowerCase();
      case 'type':
        return enrollment.planType;
      case 'premium':
        return enrollment.monthlyPremium;
      case 'status':
        return enrollment.status;
      case 'enrolled':
        return enrollment.enrolledAt;
      default:
        return '';
    }
  }

  onSort(state: SortState): void {
    this.sort.set(state);
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [enrollments, employees] = await Promise.all([this.planService.getAllEnrollments(), this.employeeService.getAll()]);
      this.enrollments.set(enrollments);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  typeTone(type: string): BadgeTone {
    return TYPE_TONES[type] ?? 'neutral';
  }

  statusTone(status: string): BadgeTone {
    return status === 'Active' ? 'success' : 'neutral';
  }
}
