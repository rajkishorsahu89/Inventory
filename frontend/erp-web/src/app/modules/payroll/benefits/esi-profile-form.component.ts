import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { EsiProfileService } from './esi-profile.service';

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-esi-profile-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './esi-profile-form.component.html',
})
export class EsiProfileFormComponent implements OnInit {
  private readonly esiProfileService = inject(EsiProfileService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Benefits (ESI)', routerLink: '/payroll/esi' }, { label: 'Enrol Employee' }];

  employees = signal<Employee[]>([]);
  loading = signal(true);
  saving = signal(false);
  error = signal('');

  form = { employeeId: '', esiNumber: '', effectiveFrom: today() };

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  async ngOnInit(): Promise<void> {
    this.employees.set(await this.employeeService.getAll());
    this.form.employeeId = this.employeeOptions()[0]?.value ?? '';
    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.esiProfileService.enrol({
        employeeId: this.form.employeeId,
        esiNumber: this.form.esiNumber,
        effectiveFrom: this.form.effectiveFrom,
      });
      this.toast.success('Employee enrolled in ESI.');
      await this.router.navigate(['/payroll/esi']);
    } catch {
      this.error.set('Could not enrol this employee — check the ESI number and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/payroll/esi']);
  }
}
