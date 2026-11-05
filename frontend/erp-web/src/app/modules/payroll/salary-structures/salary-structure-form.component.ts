import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { SalaryStructureService } from './salary-structure.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

export const MEAL_ALLOWANCE_TIERS: SelectOption[] = [
  { value: '0', label: 'None' },
  { value: '1500', label: '₹1,500 / month' },
  { value: '3000', label: '₹3,000 / month' },
  { value: '4500', label: '₹4,500 / month' },
];

export const PF_RATE_OPTIONS: SelectOption[] = [
  { value: '12', label: '12% — Statutory (default)' },
  { value: '10', label: '10% — Certain industries / <20 employees' },
  { value: '0', label: '0% — PF Exempt' },
];

export const NPS_EMPLOYER_RATE_OPTIONS: SelectOption[] = [
  { value: '0', label: '0% — No NPS (default)' },
  { value: '5', label: '5% of Basic' },
  { value: '10', label: '10% of Basic (max deductible under 80CCD(2))' },
  { value: '14', label: '14% of Basic — Central Govt equivalent' },
];

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-salary-structure-form',
  standalone: true,
  imports: [CurrencyPipe, DecimalPipe, FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent, OrgCurrencyPipe],
  templateUrl: './salary-structure-form.component.html',
})
export class SalaryStructureFormComponent implements OnInit {
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  isEdit = signal(false);
  editEmployeeName = signal('');
  editEmployeeCode = signal<string | null>(null);

  breadcrumbs = computed(() => [
    { label: 'Salary Structures', routerLink: '/payroll/salary-structures' },
    { label: this.isEdit() ? 'Edit Salary Structure' : 'Set Salary Structure' },
  ]);

  employees = signal<Employee[]>([]);
  loading = signal(true);
  saving = signal(false);
  error = signal('');

  form = {
    employeeId: '', basic: 0, hra: 0, specialAllowance: 0, effectiveFrom: today(),
    ltaAllowance: 0, mobileAllowance: 0, petrolAllowance: 0, driverAllowance: 0,
    professionalImprovementAllowance: 0, internetAllowance: 0, mealAllowance: '0',
    pfRatePct: '12', npsEmployerPct: '0',
  };

  readonly mealAllowanceTiers = MEAL_ALLOWANCE_TIERS;
  readonly pfRateOptions = PF_RATE_OPTIONS;
  readonly npsEmployerRateOptions = NPS_EMPLOYER_RATE_OPTIONS;

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  get previewGross(): number {
    return Number(this.form.basic || 0) + Number(this.form.hra || 0) + Number(this.form.specialAllowance || 0)
      + Number(this.form.ltaAllowance || 0) + Number(this.form.mobileAllowance || 0) + Number(this.form.petrolAllowance || 0)
      + Number(this.form.driverAllowance || 0) + Number(this.form.professionalImprovementAllowance || 0)
      + Number(this.form.internetAllowance || 0) + Number(+this.form.mealAllowance || 0);
  }

  get previewEmployerPf(): number {
    const basic = Number(this.form.basic || 0);
    const rate = Number(this.form.pfRatePct || 0) / 100;
    return Math.round(Math.min(basic, 15000) * rate * 100) / 100;
  }

  get pfCapPerMonth(): number {
    return Math.round(15000 * (Number(this.form.pfRatePct || 0) / 100));
  }

  async ngOnInit(): Promise<void> {
    const editEmployeeId = this.route.snapshot.paramMap.get('employeeId');

    const [employees] = await Promise.all([this.employeeService.getAll()]);
    this.employees.set(employees);

    if (editEmployeeId) {
      this.isEdit.set(true);
      const existing = await this.salaryStructureService.getByEmployeeId(editEmployeeId);
      if (existing) {
        this.form = {
          employeeId: editEmployeeId,
          basic: existing.basic,
          hra: existing.hra,
          specialAllowance: existing.specialAllowance,
          effectiveFrom: today(),
          ltaAllowance: existing.ltaAllowance ?? 0,
          mobileAllowance: existing.mobileAllowance ?? 0,
          petrolAllowance: existing.petrolAllowance ?? 0,
          driverAllowance: existing.driverAllowance ?? 0,
          professionalImprovementAllowance: existing.professionalImprovementAllowance ?? 0,
          internetAllowance: existing.internetAllowance ?? 0,
          mealAllowance: String(existing.mealAllowance ?? 0),
          pfRatePct: String(existing.employerPfRatePct ?? 12),
          npsEmployerPct: String(existing.npsEmployerContributionPct ?? 0),
        };
      } else {
        this.form.employeeId = editEmployeeId;
      }
      const emp = employees.find((e) => e.id === editEmployeeId);
      this.editEmployeeName.set(emp ? `${emp.firstName} ${emp.lastName}` : '');
      this.editEmployeeCode.set(emp?.employeeCode ?? null);
    } else {
      this.form.employeeId = this.employeeOptions()[0]?.value ?? '';
    }

    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.salaryStructureService.set({
        employeeId: this.form.employeeId,
        basic: Number(this.form.basic),
        hra: Number(this.form.hra),
        specialAllowance: Number(this.form.specialAllowance),
        effectiveFrom: this.form.effectiveFrom,
        ltaAllowance: Number(this.form.ltaAllowance || 0),
        mobileAllowance: Number(this.form.mobileAllowance || 0),
        petrolAllowance: Number(this.form.petrolAllowance || 0),
        driverAllowance: Number(this.form.driverAllowance || 0),
        professionalImprovementAllowance: Number(this.form.professionalImprovementAllowance || 0),
        internetAllowance: Number(this.form.internetAllowance || 0),
        mealAllowance: Number(this.form.mealAllowance || 0),
        employerPfRatePct: Number(this.form.pfRatePct || 12),
        npsEmployerContributionPct: Number(this.form.npsEmployerPct || 0),
      });
      this.toast.success('Salary structure saved.');
      await this.router.navigate(['/payroll/salary-structures']);
    } catch {
      this.error.set('Could not save this salary structure — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/payroll/salary-structures']);
  }
}
