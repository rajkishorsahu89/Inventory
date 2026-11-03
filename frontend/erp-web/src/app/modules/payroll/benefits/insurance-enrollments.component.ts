import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { ComboboxComponent, ComboboxOption } from '../../../shared/components/combobox.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { InsuranceEnrollment, InsurancePlan, InsurancePlanService } from './insurance-plan.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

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
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, ComboboxComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, PaginationComponent, SelectComponent, SkeletonComponent,
    SortableThComponent, StatCardComponent, TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './insurance-enrollments.component.html',
})
export class InsuranceEnrollmentsComponent implements OnInit {
  private readonly planService = inject(InsurancePlanService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Insurance Plans', routerLink: '/payroll/insurance-plans' }, { label: 'Enrollments' }];

  enrollments = signal<InsuranceEnrollment[]>([]);
  employees = signal<Employee[]>([]);
  plans = signal<InsurancePlan[]>([]);
  loading = signal(true);

  search = signal('');
  statusFilter = signal<StatusFilter>('Active');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Active', label: 'Active' },
    { value: 'Cancelled', label: 'Cancelled' },
  ];

  employeeOptions = computed<ComboboxOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}`, sublabel: e.employeeCode }))
  );

  planOptions = computed<SelectOption[]>(() =>
    this.plans().filter((p) => p.isActive).map((p) => ({ value: p.id, label: `${p.name} (${p.type})` }))
  );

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

  // Add enrollment modal
  addingEnrollment = signal(false);
  addForm = { employeeId: '', planId: '' };
  addSaving = signal(false);
  addError = signal('');

  // Cancel
  cancellingId = signal<string | null>(null);

  constructor() {
    effect(() => {
      this.filteredEnrollments();
      this.page.set(1);
    });
  }

  private sortValue(enrollment: InsuranceEnrollment, key: string): string | number {
    switch (key) {
      case 'employee': return this.employeeName(enrollment.employeeId).toLowerCase();
      case 'plan': return enrollment.planName.toLowerCase();
      case 'type': return enrollment.planType;
      case 'premium': return enrollment.monthlyPremium;
      case 'status': return enrollment.status;
      case 'enrolled': return enrollment.enrolledAt;
      default: return '';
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
      const [enrollments, employees, plans] = await Promise.all([
        this.planService.getAllEnrollments(),
        this.employeeService.getAll(),
        this.planService.getAll(),
      ]);
      this.enrollments.set(enrollments);
      this.employees.set(employees);
      this.plans.set(plans);
    } finally {
      this.loading.set(false);
    }
  }

  async refresh(): Promise<void> {
    const [enrollments, plans] = await Promise.all([
      this.planService.getAllEnrollments(),
      this.planService.getAll(),
    ]);
    this.enrollments.set(enrollments);
    this.plans.set(plans);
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

  startAdd(): void {
    this.addForm = { employeeId: this.employeeOptions()[0]?.value ?? '', planId: this.planOptions()[0]?.value ?? '' };
    this.addError.set('');
    this.addingEnrollment.set(true);
  }

  cancelAdd(): void {
    this.addingEnrollment.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addForm.employeeId || !this.addForm.planId) {
      this.addError.set('Choose an employee and a plan.');
      return;
    }
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.planService.enrolEmployee({ employeeId: this.addForm.employeeId, planId: this.addForm.planId });
      this.toast.success(`${this.employeeName(this.addForm.employeeId)} enrolled in plan.`);
      this.addingEnrollment.set(false);
      await this.refresh();
    } catch {
      this.addError.set('Could not enrol this employee — they may already be enrolled in this plan.');
    } finally {
      this.addSaving.set(false);
    }
  }

  async cancelEnrollment(enrollment: InsuranceEnrollment): Promise<void> {
    this.cancellingId.set(enrollment.id);
    try {
      await this.planService.cancelEnrollment(enrollment.id);
      this.toast.info(`${this.employeeName(enrollment.employeeId)}'s enrollment in ${enrollment.planName} cancelled.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not cancel this enrollment.');
    } finally {
      this.cancellingId.set(null);
    }
  }
}
