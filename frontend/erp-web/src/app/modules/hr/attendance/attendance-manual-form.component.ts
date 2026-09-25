import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { AttendanceAdminService, AttendanceSource } from './attendance-admin.service';

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

const SOURCE_OPTIONS: SelectOption[] = [
  { value: 'Web', label: 'Web' },
  { value: 'Mobile', label: 'Mobile' },
  { value: 'Biometric', label: 'Biometric' },
];

@Component({
  selector: 'app-attendance-manual-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './attendance-manual-form.component.html',
})
export class AttendanceManualFormComponent implements OnInit {
  private readonly attendanceAdminService = inject(AttendanceAdminService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Attendance', routerLink: '/hr/attendance' }, { label: 'Add Manual Entry' }];
  readonly sourceOptions = SOURCE_OPTIONS;

  employees = signal<Employee[]>([]);
  saving = signal(false);
  error = signal('');

  form = { employeeId: '', date: today(), checkInTime: '09:00', checkOutTime: '', source: 'Web' };

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees()
      .filter((e) => e.status === 'Active')
      .map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  async ngOnInit(): Promise<void> {
    this.employees.set(await this.employeeService.getAll());
    this.form.employeeId = this.employeeOptions()[0]?.value ?? '';
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.attendanceAdminService.createManual({
        employeeId: this.form.employeeId,
        date: this.form.date,
        // .toISOString() converts these browser-local wall-clock digits to a real
        // UTC instant before sending — CheckInAt must be true UTC everywhere,
        // same as self-check-in's DateTime.UtcNow, or lateness comparisons
        // against the shift's start time come out wrong.
        checkInAt: new Date(`${this.form.date}T${this.form.checkInTime}:00`).toISOString(),
        checkOutAt: this.form.checkOutTime ? new Date(`${this.form.date}T${this.form.checkOutTime}:00`).toISOString() : null,
        source: this.form.source as AttendanceSource,
      });
      this.toast.success('Attendance entry added.');
      await this.router.navigate(['/hr/attendance']);
    } catch {
      this.error.set('Could not add this entry — this employee may already have a record for that date.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/hr/attendance']);
  }
}
