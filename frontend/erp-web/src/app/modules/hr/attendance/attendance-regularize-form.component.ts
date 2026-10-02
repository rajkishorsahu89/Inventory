import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AttendanceAdminService, AttendanceRecordAdmin } from './attendance-admin.service';

function toTimeInput(iso: string): string {
  const date = new Date(iso);
  return `${String(date.getHours()).padStart(2, '0')}:${String(date.getMinutes()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-attendance-regularize-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './attendance-regularize-form.component.html',
})
export class AttendanceRegularizeFormComponent implements OnInit {
  private readonly attendanceAdminService = inject(AttendanceAdminService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly recordId = this.route.snapshot.paramMap.get('id')!;
  private readonly returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') ?? '/hr/attendance';;

  readonly breadcrumbs = [{ label: 'Attendance', routerLink: '/hr/attendance' }, { label: 'Regularize' }];

  record = signal<AttendanceRecordAdmin | null>(null);
  loading = signal(true);
  saving = signal(false);
  error = signal('');

  form = { date: '', checkInTime: '', checkOutTime: '' };

  async ngOnInit(): Promise<void> {
    const record = await this.attendanceAdminService.getById(this.recordId);
    this.record.set(record);
    this.form = {
      date: record.date,
      checkInTime: toTimeInput(record.checkInAt),
      checkOutTime: record.checkOutAt ? toTimeInput(record.checkOutAt) : '',
    };
    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.attendanceAdminService.regularize(this.recordId, {
        // .toISOString() converts these browser-local wall-clock digits to a real
        // UTC instant before sending — CheckInAt must be true UTC everywhere,
        // same as self-check-in's DateTime.UtcNow, or lateness comparisons
        // against the shift's start time come out wrong.
        checkInAt: new Date(`${this.form.date}T${this.form.checkInTime}:00`).toISOString(),
        checkOutAt: this.form.checkOutTime ? new Date(`${this.form.date}T${this.form.checkOutTime}:00`).toISOString() : null,
      });
      this.toast.success('Attendance record updated.');
      await this.router.navigateByUrl(this.returnUrl);
    } catch {
      this.error.set("Could not update this record — check-out can't be before check-in.");
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigateByUrl(this.returnUrl);
  }
}
