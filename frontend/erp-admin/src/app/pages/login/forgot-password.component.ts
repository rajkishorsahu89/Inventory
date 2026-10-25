import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { PasswordResetService } from '../../core/auth/password-reset.service';
import { ButtonComponent } from '../../shared/button.component';
import { InputComponent } from '../../shared/input.component';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, InputComponent],
  templateUrl: './forgot-password.component.html',
})
export class ForgotPasswordComponent {
  private readonly passwordResetService = inject(PasswordResetService);

  email = '';
  loading = signal(false);
  submitted = signal(false);

  async submit(): Promise<void> {
    if (!this.email.trim()) return;

    this.loading.set(true);
    try {
      await this.passwordResetService.requestReset(this.email);
      this.submitted.set(true);
    } finally {
      this.loading.set(false);
    }
  }
}
