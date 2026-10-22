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
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { currentFinancialYearStartYear, financialYearDisplay } from '../tax-slabs/tax-slab.service';
import { PriorEmployerIncome, PriorEmployerIncomeService } from './prior-employer-income.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const STATUS_TONES: Record<string, BadgeTone> = {
  Submitted: 'warning',
  Verified: 'success',
  Rejected: 'danger',
};

function emptyAddForm() {
  return { employeeId: '', employerName: '', incomeEarned: 0, taxDeducted: 0 };
}

@Component({
  selector: 'app-prior-employer-incomes',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent,
    TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './prior-employer-incomes.component.html',
})
export class PriorEmployerIncomesComponent implements OnInit {
  private readonly service = inject(PriorEmployerIncomeService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Payroll' }];
  readonly financialYearStartYear = currentFinancialYearStartYear();

  entries = signal<PriorEmployerIncome[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');

  filteredEntries = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.entries();
    return this.entries().filter((e) => `${this.employeeName(e.employeeId)} ${e.employerName}`.toLowerCase().includes(term));
  });

  showAddModal = signal(false);
  adding = signal(false);
  addFormError = signal('');
  addForm = emptyAddForm();

  rejectingEntry = signal<PriorEmployerIncome | null>(null);
  rejectionReason = signal('');
  rejecting = signal(false);

  readonly employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  );

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [entries, employees] = await Promise.all([this.service.getPending(), this.employeeService.getAll()]);
      this.entries.set(entries);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  financialYearLabel(startYear: number): string {
    return `FY ${financialYearDisplay(startYear)}`;
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') return err.error.error;
    return null;
  }

  async submitAddForm(): Promise<void> {
    this.addFormError.set('');
    if (!this.addForm.employeeId || !this.addForm.employerName.trim()) {
      this.addFormError.set('Choose an employee and enter the prior employer\'s name.');
      return;
    }
    if (this.addForm.taxDeducted > this.addForm.incomeEarned) {
      this.addFormError.set('Tax deducted cannot exceed income earned.');
      return;
    }

    this.adding.set(true);
    try {
      await this.service.addForEmployee({
        employeeId: this.addForm.employeeId,
        financialYearStartYear: this.financialYearStartYear,
        employerName: this.addForm.employerName.trim(),
        incomeEarned: this.addForm.incomeEarned,
        taxDeducted: this.addForm.taxDeducted,
      });
      this.toast.success(`Added ${this.employeeName(this.addForm.employeeId)}'s prior-employer income (already verified).`);
      this.addForm = emptyAddForm();
      this.showAddModal.set(false);
    } catch (err) {
      this.addFormError.set(this.extractErrorMessage(err) ?? 'Could not add this entry.');
    } finally {
      this.adding.set(false);
    }
  }

  async verify(entry: PriorEmployerIncome): Promise<void> {
    this.actingId.set(entry.id);
    try {
      await this.service.verify(entry.id);
      this.toast.success(`Verified ${this.employeeName(entry.employeeId)}'s prior-employer income.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not verify this entry.');
    } finally {
      this.actingId.set(null);
    }
  }

  openRejectModal(entry: PriorEmployerIncome): void {
    this.rejectingEntry.set(entry);
    this.rejectionReason.set('');
  }

  closeRejectModal(): void {
    this.rejectingEntry.set(null);
    this.rejectionReason.set('');
  }

  async confirmReject(): Promise<void> {
    const entry = this.rejectingEntry();
    if (!entry) return;
    this.rejecting.set(true);
    try {
      await this.service.reject(entry.id, this.rejectionReason().trim() || null);
      this.toast.info(`Rejected ${this.employeeName(entry.employeeId)}'s prior-employer income.`);
      this.closeRejectModal();
      await this.refresh();
    } catch {
      this.toast.error('Could not reject this entry.');
    } finally {
      this.rejecting.set(false);
    }
  }
}
