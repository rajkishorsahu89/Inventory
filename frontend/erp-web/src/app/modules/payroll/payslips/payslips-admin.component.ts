import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { PayslipService, PayslipSummary } from './payslip.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-payslips-admin',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe],
  templateUrl: './payslips-admin.component.html',
})
export class PayslipsAdminComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly payslipService = inject(PayslipService);

  loadingEmployees = signal(true);
  loadingPayslips = signal(false);
  downloading = signal<string | null>(null);

  employees = signal<Employee[]>([]);
  selectedEmployee = signal<Employee | null>(null);
  payslips = signal<PayslipSummary[]>([]);
  search = signal('');

  readonly filteredEmployees = computed(() => {
    const q = this.search().toLowerCase();
    return this.employees().filter(
      (e) =>
        e.status === 'Active' &&
        (`${e.firstName} ${e.lastName}`.toLowerCase().includes(q) ||
          e.employeeCode.toLowerCase().includes(q) ||
          (e.departmentName ?? '').toLowerCase().includes(q)),
    );
  });

  readonly currentYear = new Date().getFullYear();

  readonly thisYearPayslips = computed(() =>
    this.payslips().filter((p) => p.payPeriodYear === this.currentYear),
  );

  readonly avgNetPay = computed(() => {
    const slips = this.thisYearPayslips();
    return slips.length === 0 ? 0 : Math.round(slips.reduce((s, p) => s + p.netPay, 0) / slips.length);
  });

  statusTone(status: string): BadgeTone {
    if (status === 'Completed') return 'success';
    if (status === 'Processing') return 'primary';
    return 'warning';
  }

  monthLabel(month: number, year: number): string {
    return new Date(year, month - 1, 1).toLocaleString('en-US', { month: 'long', year: 'numeric' });
  }

  async selectEmployee(emp: Employee): Promise<void> {
    this.selectedEmployee.set(emp);
    this.payslips.set([]);
    this.search.set('');
    this.loadingPayslips.set(true);
    const slips = await this.payslipService.getForEmployee(emp.id);
    slips.sort((a, b) => b.payPeriodYear - a.payPeriodYear || b.payPeriodMonth - a.payPeriodMonth);
    this.payslips.set(slips);
    this.loadingPayslips.set(false);
  }

  async downloadPdf(payslip: PayslipSummary): Promise<void> {
    const emp = this.selectedEmployee();
    if (!emp) return;
    const key = payslip.payrollRunId;
    this.downloading.set(key);
    const fileName = `payslip-${emp.employeeCode}-${payslip.payPeriodYear}-${String(payslip.payPeriodMonth).padStart(2, '0')}.pdf`;
    try {
      await this.payslipService.downloadPdf(emp.id, payslip.payrollRunId, fileName);
    } finally {
      this.downloading.set(null);
    }
  }

  async ngOnInit(): Promise<void> {
    const emps = await this.employeeService.getAll();
    emps.sort((a, b) => `${a.firstName} ${a.lastName}`.localeCompare(`${b.firstName} ${b.lastName}`));
    this.employees.set(emps);
    this.loadingEmployees.set(false);
  }
}
