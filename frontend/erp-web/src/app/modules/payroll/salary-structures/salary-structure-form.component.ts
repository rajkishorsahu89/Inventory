import { CurrencyPipe } from '@angular/common';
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

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-salary-structure-form',
  standalone: true,
  imports: [CurrencyPipe, FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent, OrgCurrencyPipe],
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

  breadcrumbs = computed(() => [
    { label: 'Salary Structures', routerLink: '/payroll/salary-structures' },
    { label: this.isEdit() ? 'Edit Salary Structure' : 'Set Salary Structure' },
  ]);

  employees = signal<Employee[]>([]);
  loading = signal(true);
  saving = signal(false);
  error = signal('');

  form = { employeeId: '', basic: 0, hra: 0, specialAllowance: 0, effectiveFrom: today() };

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  previewGross = computed(() => Number(this.form.basic || 0) + Number(this.form.hra || 0) + Number(this.form.specialAllowance || 0));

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
        };
      } else {
        this.form.employeeId = editEmployeeId;
      }
      const emp = employees.find((e) => e.id === editEmployeeId);
      this.editEmployeeName.set(emp ? `${emp.firstName} ${emp.lastName}` : '');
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
