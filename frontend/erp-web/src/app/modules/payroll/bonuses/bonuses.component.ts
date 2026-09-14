import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { Bonus, BonusService } from './bonus.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Paid: 'success',
};

type StatusFilter = 'All' | 'Pending' | 'Paid';

@Component({
  selector: 'app-bonuses',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent, SelectComponent, SkeletonComponent],
  templateUrl: './bonuses.component.html',
})
export class BonusesComponent implements OnInit {
  private readonly bonusService = inject(BonusService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  bonuses = signal<Bonus[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);

  showForm = signal(false);
  granting = signal(false);
  formError = signal('');
  form = { employeeId: '', amount: 0, reason: '' };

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

  async submit(): Promise<void> {
    this.formError.set('');
    if (!this.form.employeeId || !this.form.amount || !this.form.reason.trim()) {
      this.formError.set('Choose an employee, an amount, and a reason.');
      return;
    }

    this.granting.set(true);
    try {
      await this.bonusService.grant({
        employeeId: this.form.employeeId,
        amount: this.form.amount,
        reason: this.form.reason.trim(),
      });
      this.toast.success(`Granted a bonus to ${this.employeeName(this.form.employeeId)}.`);
      this.form = { employeeId: '', amount: 0, reason: '' };
      this.showForm.set(false);
      await this.refresh();
    } catch (err) {
      this.formError.set(this.extractErrorMessage(err) ?? 'Could not grant this bonus.');
    } finally {
      this.granting.set(false);
    }
  }
}
