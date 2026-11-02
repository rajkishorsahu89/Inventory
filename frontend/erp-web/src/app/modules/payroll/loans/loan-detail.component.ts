import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { Loan, LoanRepaymentEntry, LoanService } from './loan.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const REPAYMENT_STATUS_TONES: Record<string, BadgeTone> = {
  Paid: 'success',
  Pending: 'warning',
  Overdue: 'danger',
};

const LOAN_STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Active: 'success',
  Closed: 'neutral',
  Rejected: 'danger',
};

@Component({
  selector: 'app-loan-detail',
  standalone: true,
  imports: [
    DatePipe, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe],
  templateUrl: './loan-detail.component.html',
})
export class LoanDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly loanService = inject(LoanService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  loan = signal<Loan | null>(null);
  schedule = signal<LoanRepaymentEntry[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);

  paidCount = computed(() => this.schedule().filter((e) => e.status === 'Paid').length);
  remainingCount = computed(() => this.schedule().filter((e) => e.status !== 'Paid').length);
  totalPaid = computed(() => this.schedule().filter((e) => e.status === 'Paid').reduce((s, e) => s + e.emiAmount, 0));

  readonly breadcrumbs = [{ label: 'Payroll' }, { label: 'Loans', routerLink: '/payroll/loans' }];

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.loading.set(true);
    try {
      const [loan, schedule, employees] = await Promise.all([
        this.loanService.getById(id),
        this.loanService.getRepaymentSchedule(id),
        this.employeeService.getAll(),
      ]);
      this.loan.set(loan);
      this.schedule.set(schedule);
      this.employees.set(employees);
    } catch {
      this.toast.error('Could not load loan details.');
    } finally {
      this.loading.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const emp = this.employees().find((e) => e.id === employeeId);
    return emp ? `${emp.firstName} ${emp.lastName}` : 'Unknown employee';
  }

  loanStatusTone(status: string): BadgeTone {
    return LOAN_STATUS_TONES[status] ?? 'neutral';
  }

  repaymentTone(status: string): BadgeTone {
    return REPAYMENT_STATUS_TONES[status] ?? 'neutral';
  }
}
