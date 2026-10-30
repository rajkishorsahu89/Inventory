import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { LeavePolicyService } from './leave-policy.service';
import { LeaveAdminService } from './leave-admin.service';

function parseDateOnly(s: string): Date {
  const [y, m, d] = s.split('-').map(Number);
  return new Date(y, m - 1, d);
}

function countWorkdays(start: string, end: string): number {
  if (!start || !end) return 0;
  const s = parseDateOnly(start);
  const e = parseDateOnly(end);
  if (e < s) return 0;
  let count = 0;
  const cur = new Date(s);
  while (cur <= e) {
    const day = cur.getDay();
    if (day !== 0 && day !== 6) count++;
    cur.setDate(cur.getDate() + 1);
  }
  return count;
}

@Component({
  selector: 'app-leave-apply',
  standalone: true,
  imports: [
    FormsModule, RouterLink,
    ButtonComponent, IconComponent, PageHeaderComponent, SelectComponent, SkeletonComponent,
  ],
  templateUrl: './leave-apply.component.html',
})
export class LeaveApplyComponent implements OnInit {
  private readonly leaveAdmin = inject(LeaveAdminService);
  private readonly leavePolicyService = inject(LeavePolicyService);
  private readonly empService = inject(EmployeeService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [
    { label: 'Leave', routerLink: '/hr/leave' },
    { label: 'Apply on Behalf' },
  ];

  loading = signal(true);
  submitting = signal(false);
  error = signal('');

  employees = signal<Employee[]>([]);
  leaveTypeOptions = signal<SelectOption[]>([]);

  employeeSearch = signal('');
  selectedEmployee = signal<Employee | null>(null);
  showEmployeeDropdown = signal(false);

  form = { leaveType: '', startDate: '', endDate: '', reason: '' };

  readonly filteredEmployees = computed(() => {
    const q = this.employeeSearch().toLowerCase().trim();
    if (!q) return this.employees().slice(0, 10);
    return this.employees()
      .filter((e) => `${e.firstName} ${e.lastName}`.toLowerCase().includes(q) || e.employeeCode.toLowerCase().includes(q))
      .slice(0, 10);
  });

  readonly workdays = computed(() => countWorkdays(this.form.startDate, this.form.endDate));

  readonly todayIso = (() => {
    const d = new Date();
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  })();

  async ngOnInit(): Promise<void> {
    const [emps, policies] = await Promise.allSettled([
      this.empService.getAll(),
      this.leavePolicyService.getAll(),
    ]);
    if (emps.status === 'fulfilled') this.employees.set(emps.value.filter((e) => e.status === 'Active'));
    if (policies.status === 'fulfilled') {
      const active = policies.value.filter((p) => p.isActive);
      this.leaveTypeOptions.set(active.map((p) => ({ value: p.code, label: p.name })));
      if (active.length > 0) this.form.leaveType = active[0].code;
    }
    this.loading.set(false);
  }

  selectEmployee(emp: Employee): void {
    this.selectedEmployee.set(emp);
    this.employeeSearch.set(`${emp.firstName} ${emp.lastName}`);
    this.showEmployeeDropdown.set(false);
  }

  clearEmployee(): void {
    this.selectedEmployee.set(null);
    this.employeeSearch.set('');
  }

  onEmployeeInput(): void {
    this.selectedEmployee.set(null);
    this.showEmployeeDropdown.set(true);
  }

  async submit(): Promise<void> {
    this.error.set('');
    const emp = this.selectedEmployee();
    if (!emp) { this.error.set('Select an employee.'); return; }
    if (!this.form.startDate || !this.form.endDate) { this.error.set('Select start and end dates.'); return; }
    if (parseDateOnly(this.form.endDate) < parseDateOnly(this.form.startDate)) {
      this.error.set('End date must be on or after start date.');
      return;
    }
    if (!this.form.reason.trim()) { this.error.set('Provide a reason.'); return; }

    this.submitting.set(true);
    try {
      await this.leaveAdmin.create({
        employeeId: emp.id,
        leaveType: this.form.leaveType,
        startDate: this.form.startDate,
        endDate: this.form.endDate,
        reason: this.form.reason.trim(),
      });
      this.toast.success(`Leave request submitted for ${emp.firstName} ${emp.lastName}.`);
      await this.router.navigateByUrl('/hr/leave');
    } catch {
      this.error.set('Could not submit the leave request. Please try again.');
    } finally {
      this.submitting.set(false);
    }
  }
}
