import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { Bonus, BonusService } from './bonus.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Paid: 'success',
};

type StatusFilter = 'All' | 'Pending' | 'Paid';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-bonuses',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, PaginationComponent, SelectComponent, SkeletonComponent, SortableThComponent, StatCardComponent, TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './bonuses.component.html',
})
export class BonusesComponent implements OnInit {
  private readonly bonusService = inject(BonusService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  bonuses = signal<Bonus[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);

  totalBonusAmount = computed(() => this.bonuses().reduce((s, b) => s + b.amount, 0));
  pendingBonusCount = computed(() => this.bonuses().filter((b) => b.status === 'Pending').length);
  paidBonusCount = computed(() => this.bonuses().filter((b) => b.status === 'Paid').length);

  showForm = signal(false);
  granting = signal(false);
  formError = signal('');
  form = { employeeId: '', amount: 0, reason: '' };
  editingBonus = signal<Bonus | null>(null);
  showConfirmGrant = signal(false);

  confirmCancelBonus = signal<Bonus | null>(null);
  cancelling = signal(false);

  startAdd(): void {
    this.form = { employeeId: this.employeeOptions()[0]?.value ?? '', amount: 0, reason: '' };
    this.formError.set('');
    this.editingBonus.set(null);
    this.showConfirmGrant.set(false);
    this.showForm.set(true);
  }

  startEdit(bonus: Bonus): void {
    this.form = { employeeId: bonus.employeeId, amount: bonus.amount, reason: bonus.reason };
    this.formError.set('');
    this.editingBonus.set(bonus);
    this.showConfirmGrant.set(false);
    this.showForm.set(true);
  }

  cancelAdd(): void {
    this.showForm.set(false);
    this.editingBonus.set(null);
    this.showConfirmGrant.set(false);
  }

  backToForm(): void {
    this.showConfirmGrant.set(false);
    this.formError.set('');
  }

  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Pending', label: 'Pending' },
    { value: 'Paid', label: 'Paid' },
  ];

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  filteredBonuses = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.bonuses().filter((b) => {
      if (status !== 'All' && b.status !== status) return false;
      if (!term) return true;
      const haystack = `${this.employeeName(b.employeeId)} ${b.reason}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sort = signal<SortState | null>({ key: 'granted', direction: 'desc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  sortedBonuses = computed(() => {
    const state = this.sort();
    const list = [...this.filteredBonuses()];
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

  pagedBonuses = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedBonuses().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredBonuses();
      this.page.set(1);
    });
  }

  private sortValue(bonus: Bonus, key: string): string | number {
    switch (key) {
      case 'employee':
        return this.employeeName(bonus.employeeId).toLowerCase();
      case 'amount':
        return bonus.amount;
      case 'granted':
        return bonus.grantedAt;
      case 'status':
        return bonus.status;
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
      const [bonuses, employees] = await Promise.all([this.bonusService.getAll(), this.employeeService.getAll()]);
      this.bonuses.set(bonuses);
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

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') return err.error.error;
    return null;
  }

  askCancel(bonus: Bonus): void {
    this.confirmCancelBonus.set(bonus);
  }

  dismissCancel(): void {
    this.confirmCancelBonus.set(null);
  }

  async confirmCancel(): Promise<void> {
    const bonus = this.confirmCancelBonus();
    if (!bonus) return;
    this.cancelling.set(true);
    try {
      await this.bonusService.cancel(bonus.id);
      this.confirmCancelBonus.set(null);
      this.toast.success('Bonus cancelled.');
      await this.refresh();
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not cancel this bonus.');
    } finally {
      this.cancelling.set(false);
    }
  }

  async submit(): Promise<void> {
    this.formError.set('');
    if (!this.form.employeeId || !this.form.amount || !this.form.reason.trim()) {
      this.formError.set('Choose an employee, an amount, and a reason.');
      return;
    }

    const editing = this.editingBonus();
    if (editing) {
      this.granting.set(true);
      try {
        await this.bonusService.update(editing.id, this.form.amount, this.form.reason.trim());
        this.toast.success('Bonus updated.');
        this.cancelAdd();
        await this.refresh();
      } catch (err) {
        this.formError.set(this.extractErrorMessage(err) ?? 'Could not update this bonus.');
      } finally {
        this.granting.set(false);
      }
    } else {
      this.showConfirmGrant.set(true);
    }
  }

  async confirmGrant(): Promise<void> {
    this.granting.set(true);
    try {
      await this.bonusService.grant({
        employeeId: this.form.employeeId,
        amount: this.form.amount,
        reason: this.form.reason.trim(),
      });
      this.toast.success(`Granted a bonus to ${this.employeeName(this.form.employeeId)}.`);
      this.cancelAdd();
      await this.refresh();
    } catch (err) {
      this.formError.set(this.extractErrorMessage(err) ?? 'Could not grant this bonus.');
      this.showConfirmGrant.set(false);
    } finally {
      this.granting.set(false);
    }
  }
}
