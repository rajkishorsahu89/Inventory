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
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { Loan, LoanService } from './loan.service';
import { RouterLink } from '@angular/router';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { InputComponent } from '../../../shared/components/input.component';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Active: 'success',
  Closed: 'neutral',
  Rejected: 'danger',
};

type StatusFilter = 'All' | 'Pending' | 'Active' | 'Closed' | 'Rejected';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-loans',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, PaginationComponent, RouterLink, SelectComponent,
    SkeletonComponent, SortableThComponent, StatCardComponent, TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './loans.component.html',
})
export class LoansComponent implements OnInit {
  private readonly loanService = inject(LoanService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  loans = signal<Loan[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);

  confirmLoan = signal<{ loan: Loan; action: 'approve' | 'reject' } | null>(null);

  // Admin loan creation
  showCreateForm = signal(false);
  createForm = { employeeId: '', principalAmount: 0, monthlyEmi: 0, tenureMonths: 12, interestRateAnnual: 0, purpose: '', disbursedOn: new Date().toISOString().slice(0, 10) };
  creating = signal(false);
  createError = signal('');

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  );

  activeLoanCount = computed(() => this.loans().filter((l) => l.status === 'Active').length);
  pendingLoanCount = computed(() => this.loans().filter((l) => l.status === 'Pending').length);
  totalOutstanding = computed(() =>
    this.loans().filter((l) => l.status === 'Active').reduce((s, l) => s + l.outstandingBalance, 0),
  );

  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Pending', label: 'Pending' },
    { value: 'Active', label: 'Active' },
    { value: 'Closed', label: 'Closed' },
    { value: 'Rejected', label: 'Rejected' },
  ];

  filteredLoans = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.loans().filter((l) => {
      if (status !== 'All' && l.status !== status) return false;
      if (!term) return true;
      const haystack = `${this.employeeName(l.employeeId)} ${l.purpose}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sort = signal<SortState | null>({ key: 'requested', direction: 'desc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  sortedLoans = computed(() => {
    const state = this.sort();
    const list = [...this.filteredLoans()];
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

  pagedLoans = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedLoans().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredLoans();
      this.page.set(1);
    });
  }

  private sortValue(loan: Loan, key: string): string | number {
    switch (key) {
      case 'employee':
        return this.employeeName(loan.employeeId).toLowerCase();
      case 'principal':
        return loan.principalAmount;
      case 'emi':
        return loan.monthlyEmi;
      case 'outstanding':
        return loan.outstandingBalance;
      case 'requested':
        return loan.requestedAt;
      case 'status':
        return loan.status;
      default:
        return '';
    }
  }

  onSort(state: SortState): void {
    this.sort.set(state);
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [loans, employees] = await Promise.all([this.loanService.getAll(), this.employeeService.getAll()]);
      this.loans.set(loans);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  openCreateForm(): void {
    this.createForm = {
      employeeId: this.employeeOptions()[0]?.value ?? '',
      principalAmount: 0,
      monthlyEmi: 0,
      tenureMonths: 12,
      interestRateAnnual: 0,
      purpose: '',
      disbursedOn: new Date().toISOString().slice(0, 10),
    };
    this.createError.set('');
    this.showCreateForm.set(true);
  }

  cancelCreateForm(): void {
    this.showCreateForm.set(false);
  }

  async submitCreate(): Promise<void> {
    const { employeeId, principalAmount, monthlyEmi, tenureMonths, purpose, disbursedOn } = this.createForm;
    if (!employeeId || !principalAmount || !monthlyEmi || !purpose.trim() || !disbursedOn) {
      this.createError.set('Fill in all required fields.');
      return;
    }
    this.creating.set(true);
    this.createError.set('');
    try {
      await this.loanService.create({
        employeeId,
        principalAmount: Number(principalAmount),
        monthlyEmi: Number(monthlyEmi),
        tenureMonths: Number(tenureMonths),
        interestRateAnnual: Number(this.createForm.interestRateAnnual),
        purpose: purpose.trim(),
        disbursedOn,
      });
      this.toast.success(`Loan created for ${this.employeeName(employeeId)}.`);
      this.showCreateForm.set(false);
      await this.refresh();
    } catch {
      this.createError.set('Could not create this loan — check the details and try again.');
    } finally {
      this.creating.set(false);
    }
  }

  askApprove(loan: Loan): void {
    this.confirmLoan.set({ loan, action: 'approve' });
  }

  askReject(loan: Loan): void {
    this.confirmLoan.set({ loan, action: 'reject' });
  }

  dismissConfirm(): void {
    this.confirmLoan.set(null);
  }

  async confirmAction(): Promise<void> {
    const pending = this.confirmLoan();
    if (!pending) return;
    const { loan, action } = pending;
    this.actingId.set(loan.id);
    try {
      if (action === 'approve') {
        await this.loanService.approve(loan.id);
        this.toast.success(`Approved ${this.employeeName(loan.employeeId)}'s loan.`);
      } else {
        await this.loanService.reject(loan.id);
        this.toast.info(`Rejected ${this.employeeName(loan.employeeId)}'s loan.`);
      }
      this.confirmLoan.set(null);
      await this.refresh();
    } catch {
      this.toast.error(
        action === 'approve'
          ? 'Could not approve this loan — the employee may already have an active loan.'
          : 'Could not reject this loan.',
      );
    } finally {
      this.actingId.set(null);
    }
  }
}
