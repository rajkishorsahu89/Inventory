import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { PayrollRunService, PayrollRunSummary } from '../runs/payroll-run.service';
import { currentFinancialYearStartYear, financialYearDisplay } from '../tax-slabs/tax-slab.service';
import { ComplianceExportService } from './compliance-export.service';

const QUARTER_OPTIONS: SelectOption[] = [
  { value: '1', label: 'Q1 (Apr-Jun)' },
  { value: '2', label: 'Q2 (Jul-Sep)' },
  { value: '3', label: 'Q3 (Oct-Dec)' },
  { value: '4', label: 'Q4 (Jan-Mar)' },
];

const HALF_OPTIONS: SelectOption[] = [
  { value: '1', label: 'April-September' },
  { value: '2', label: 'October-March' },
];

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

function currentPeriod() {
  const now = new Date();
  return { month: now.getMonth() + 1, year: now.getFullYear() };
}

@Component({
  selector: 'app-compliance-exports',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent],
  templateUrl: './compliance-exports.component.html',
})
export class ComplianceExportsComponent implements OnInit {
  private readonly complianceExportService = inject(ComplianceExportService);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Payroll' }];
  readonly quarterOptions = QUARTER_OPTIONS;
  readonly halfOptions = HALF_OPTIONS;

  private readonly currentFy = currentFinancialYearStartYear();
  readonly financialYearOptions = [this.currentFy - 1, this.currentFy].map((year) => ({
    value: String(year),
    label: `FY ${financialYearDisplay(year)}`,
  }));

  financialYearStartYear = String(this.currentFy);
  quarter = '1';
  downloadingForm24Q = signal(false);

  tdsChallanPeriod = currentPeriod();
  downloadingTdsChallan = signal(false);

  pfEcrPeriod = currentPeriod();
  downloadingPfEcr = signal(false);

  esiReturnFinancialYearStartYear = String(this.currentFy);
  esiReturnHalf = '1';
  downloadingEsiReturn = signal(false);

  // Form 16
  employees = signal<Employee[]>([]);
  form16EmployeeId = '';
  form16FinancialYearStartYear = String(this.currentFy);
  downloadingForm16 = signal(false);

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  );

  loadingRuns = signal(true);
  completedRuns = signal<PayrollRunSummary[]>([]);
  selectedPayrollRunId = '';
  downloadingSalaryBankFile = signal(false);

  get completedRunOptions(): SelectOption[] {
    return this.completedRuns().map((r) => ({
      value: r.id,
      label: `${this.monthName(r.payPeriodMonth)} ${r.payPeriodYear} — ${r.employeeCount} employee${r.employeeCount === 1 ? '' : 's'}`,
    }));
  }

  async ngOnInit(): Promise<void> {
    this.loadingRuns.set(true);
    try {
      const [runs, employees] = await Promise.all([
        this.payrollRunService.getAll(),
        this.employeeService.getAll(),
      ]);
      this.completedRuns.set(runs.filter((r) => r.status === 'Completed'));
      this.selectedPayrollRunId = this.completedRuns()[0]?.id ?? '';
      this.employees.set(employees);
      this.form16EmployeeId = employees[0]?.id ?? '';
    } finally {
      this.loadingRuns.set(false);
    }
  }

  async downloadSalaryBankFile(): Promise<void> {
    if (!this.selectedPayrollRunId) return;

    this.downloadingSalaryBankFile.set(true);
    try {
      const run = this.completedRuns().find((r) => r.id === this.selectedPayrollRunId);
      const fileName = run ? `Salary-Bank-File-${run.payPeriodYear}-${String(run.payPeriodMonth).padStart(2, '0')}.csv` : 'Salary-Bank-File.csv';
      await this.complianceExportService.downloadSalaryBankFile(this.selectedPayrollRunId, fileName);
      this.toast.success('Salary bank file generated.');
    } catch {
      this.toast.error('Could not generate the salary bank file for that run.');
    } finally {
      this.downloadingSalaryBankFile.set(false);
    }
  }

  async downloadForm16(): Promise<void> {
    if (!this.form16EmployeeId) return;
    this.downloadingForm16.set(true);
    try {
      const fy = Number(this.form16FinancialYearStartYear);
      const emp = this.employees().find((e) => e.id === this.form16EmployeeId);
      const empName = emp ? `${emp.firstName}-${emp.lastName}` : this.form16EmployeeId;
      const fileName = `Form16-${empName}-FY${financialYearDisplay(fy)}.pdf`;
      await this.complianceExportService.downloadForm16(this.form16EmployeeId, fy, fileName);
      this.toast.success('Form 16 generated.');
    } catch {
      this.toast.error('Could not generate Form 16 — no completed payroll for that employee and year.');
    } finally {
      this.downloadingForm16.set(false);
    }
  }

  async downloadTdsChallan(): Promise<void> {
    this.downloadingTdsChallan.set(true);
    try {
      const month = Number(this.tdsChallanPeriod.month);
      const year = Number(this.tdsChallanPeriod.year);
      const pad = String(month).padStart(2, '0');
      const fileName = `TDS-Challan-${year}-${pad}.txt`;
      await this.complianceExportService.downloadTdsChallan(month, year, fileName);
      this.toast.success('TDS challan summary generated.');
    } catch {
      this.toast.error('Could not generate TDS challan — no completed payroll for that month.');
    } finally {
      this.downloadingTdsChallan.set(false);
    }
  }

  async downloadForm24Q(): Promise<void> {
    this.downloadingForm24Q.set(true);
    try {
      const fy = Number(this.financialYearStartYear);
      const q = Number(this.quarter);
      const fileName = `Form24Q-Q${q}-${financialYearDisplay(fy)}.txt`;
      await this.complianceExportService.downloadForm24Q(fy, q, fileName);
      this.toast.success('Form 24Q generated.');
    } catch {
      this.toast.error('Could not generate Form 24Q — no completed payroll for that quarter.');
    } finally {
      this.downloadingForm24Q.set(false);
    }
  }

  async downloadPfEcr(): Promise<void> {
    this.downloadingPfEcr.set(true);
    try {
      const month = Number(this.pfEcrPeriod.month);
      const year = Number(this.pfEcrPeriod.year);
      const fileName = `PF-ECR-${year}-${String(month).padStart(2, '0')}.txt`;
      await this.complianceExportService.downloadPfEcr(month, year, fileName);
      this.toast.success('PF ECR generated.');
    } catch {
      this.toast.error('Could not generate PF ECR — no completed payroll with PF contributions for that month.');
    } finally {
      this.downloadingPfEcr.set(false);
    }
  }

  async downloadEsiReturn(): Promise<void> {
    this.downloadingEsiReturn.set(true);
    try {
      const fy = Number(this.esiReturnFinancialYearStartYear);
      const half = Number(this.esiReturnHalf);
      const fileName = `ESI-Return-H${half}-${financialYearDisplay(fy)}.txt`;
      await this.complianceExportService.downloadEsiReturn(fy, half, fileName);
      this.toast.success('ESI Return generated.');
    } catch {
      this.toast.error('Could not generate ESI Return — no completed payroll with ESI contributions for that half.');
    } finally {
      this.downloadingEsiReturn.set(false);
    }
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }
}
