import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../branches/branch.service';
import { Department, DepartmentService } from '../departments/department.service';
import { Designation, DesignationService } from '../designations/designation.service';
import { Employee, EmployeeService } from './employee.service';

// Same two options Team's own Invite User form offers — a new employee's login
// (if they get one at all) starts as self-service only; an admin can promote
// them from Team afterward.
const ROLE_OPTIONS: SelectOption[] = [
  { value: '', label: "Don't create a login yet" },
  { value: 'Employee', label: 'Employee — self service only' },
  { value: 'Admin', label: 'Admin — full access' },
];

@Component({
  selector: 'app-employee-form',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './employee-form.component.html',
})
export class EmployeeFormComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly departmentService = inject(DepartmentService);
  private readonly designationService = inject(DesignationService);
  private readonly branchService = inject(BranchService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Employees', routerLink: '/hr/employees' }, { label: 'New Employee' }];
  readonly roleOptions = ROLE_OPTIONS;

  employees = signal<Employee[]>([]);
  departments = signal<Department[]>([]);
  designations = signal<Designation[]>([]);
  branches = signal<Branch[]>([]);
  saving = signal(false);
  error = signal('');

  form = {
    firstName: '', lastName: '', email: '', dateOfJoining: '', departmentId: '', designationId: '', branchId: '', managerId: '',
    roleName: 'Employee',
  };

  managerOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No manager' },
    ...this.employees()
      .filter((e) => e.status === 'Active')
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

  branchOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No branch' },
    ...this.branches().map((b) => ({ value: b.id, label: b.name })),
  ]);

  async ngOnInit(): Promise<void> {
    const [employees, departments, designations, branches] = await Promise.all([
      this.employeeService.getAll(),
      this.departmentService.getAll(),
      this.designationService.getAll(),
      this.branchService.getAll(),
    ]);
    this.employees.set(employees);
    this.departments.set(departments);
    this.designations.set(designations);
    this.branches.set(branches);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.employeeService.create({
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        email: this.form.email,
        dateOfJoining: this.form.dateOfJoining,
        departmentId: this.form.departmentId || null,
        designationId: this.form.designationId || null,
        branchId: this.form.branchId || null,
        managerId: this.form.managerId || null,
        roleName: this.form.roleName || null,
      });
      this.toast.success(
        this.form.roleName
          ? `${this.form.firstName} ${this.form.lastName} added and invited to sign in.`
          : `${this.form.firstName} ${this.form.lastName} added.`,
      );
      await this.router.navigate(['/hr/employees']);
    } catch {
      this.error.set('Could not create employee — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/hr/employees']);
  }
}
