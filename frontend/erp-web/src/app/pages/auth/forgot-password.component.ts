import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { PasswordResetService } from '../../core/auth/password-reset.service';
import { ThemeService } from '../../core/theme/theme.service';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [FormsModule, RouterLink, BrandLogoComponent, ButtonComponent, IconComponent, InputComponent],
  templateUrl: './forgot-password.component.html',
})
export class ForgotPasswordComponent {
  private readonly passwordResetService = inject(PasswordResetService);
  protected readonly theme = inject(ThemeService);

  email = '';
  loading = signal(false);
  submitted = signal(false);

  async submit(): Promise<void> {
    if (!this.email.trim()) return;

    this.loading.set(true);
    try {
      // Always shows the same generic message, whether or not the email exists —
      // the backend is deliberately silent about that too.
      await this.passwordResetService.requestReset(this.email);
      this.submitted.set(true);
    } finally {
      this.loading.set(false);
    }
  }
}
