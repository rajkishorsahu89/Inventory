import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { Loan, LoanService } from './loan.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Active: 'success',
  Closed: 'neutral',
  Rejected: 'danger',
};

type StatusFilter = 'All' | 'Pending' | 'Active' | 'Closed' | 'Rejected';

@Component({
  selector: 'app-loans',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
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

  async approve(loan: Loan): Promise<void> {
    this.actingId.set(loan.id);
    try {
      await this.loanService.approve(loan.id);
      this.toast.success(`Approved ${this.employeeName(loan.employeeId)}'s loan.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not approve this loan — the employee may already have an active loan.');
    } finally {
      this.actingId.set(null);
    }
  }

  async reject(loan: Loan): Promise<void> {
    this.actingId.set(loan.id);
    try {
      await this.loanService.reject(loan.id);
      this.toast.info(`Rejected ${this.employeeName(loan.employeeId)}'s loan.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not reject this loan.');
    } finally {
      this.actingId.set(null);
    }
  }
}
