import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { StaffService } from '../../core/staff/staff.service';

@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './change-password.component.html',
})
export class ChangePasswordComponent {
  private readonly staffService = inject(StaffService);

  currentPassword = '';
  newPassword = '';
  saving = signal(false);
  error = signal<string | null>(null);
  success = signal(false);

  async submit(): Promise<void> {
    this.saving.set(true);
    this.error.set(null);
    this.success.set(false);
    try {
      await this.staffService.changePassword(this.currentPassword, this.newPassword);
      this.currentPassword = '';
      this.newPassword = '';
      this.success.set(true);
    } catch (err) {
      const message =
        err instanceof HttpErrorResponse && typeof err.error?.error === 'string'
          ? err.error.error
          : 'Could not change your password.';
      this.error.set(message);
    } finally {
      this.saving.set(false);
    }
  }
}
