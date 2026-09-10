import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Department, DepartmentService } from '../departments/department.service';
import { Designation, DesignationService } from '../designations/designation.service';
import { Employee, EmployeeService } from './employee.service';

@Component({
  selector: 'app-employee-edit-form',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent],
  templateUrl: './employee-edit-form.component.html',
})
export class EmployeeEditFormComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly departmentService = inject(DepartmentService);
  private readonly designationService = inject(DesignationService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly employeeId = this.route.snapshot.paramMap.get('id')!;

  readonly breadcrumbs = [{ label: 'Employees', routerLink: '/hr/employees' }, { label: 'Edit Employee' }];

  employees = signal<Employee[]>([]);
  departments = signal<Department[]>([]);
  designations = signal<Designation[]>([]);
  loading = signal(true);
  saving = signal(false);
  error = signal('');

  form = { firstName: '', lastName: '', email: '', dateOfJoining: '', departmentId: '', designationId: '', managerId: '' };

  managerOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No manager' },
    ...this.employees()
      .filter((e) => e.status === 'Active' && e.id !== this.employeeId)
      .map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  ]);

  departmentOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No department' },
    ...this.departments().map((d) => ({ value: d.id, label: d.name })),
  ]);

  designationOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No designation' },
    ...this.designations().map((d) => ({ value: d.id, label: d.name })),
  ]);

  async ngOnInit(): Promise<void> {
    const [employee, employees, departments, designations] = await Promise.all([
      this.employeeService.getById(this.employeeId),
      this.employeeService.getAll(),
      this.departmentService.getAll(),
      this.designationService.getAll(),
    ]);
    this.employees.set(employees);
    this.departments.set(departments);
    this.designations.set(designations);
    this.form = {
      firstName: employee.firstName,
      lastName: employee.lastName,
      email: employee.email,
      dateOfJoining: employee.dateOfJoining,
      departmentId: employee.departmentId ?? '',
      designationId: employee.designationId ?? '',
      managerId: employee.managerId ?? '',
    };
    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.employeeService.update(this.employeeId, {
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        email: this.form.email,
        dateOfJoining: this.form.dateOfJoining,
        departmentId: this.form.departmentId || null,
        designationId: this.form.designationId || null,
        managerId: this.form.managerId || null,
      });
      this.toast.success('Employee updated.');
      await this.router.navigate(['/hr/employees', this.employeeId]);
    } catch {
      this.error.set('Could not save these changes — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/hr/employees', this.employeeId]);
  }
}
