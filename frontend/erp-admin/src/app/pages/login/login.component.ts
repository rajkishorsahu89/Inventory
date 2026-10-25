import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ButtonComponent } from '../../shared/button.component';
import { InputComponent } from '../../shared/input.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, InputComponent],
  templateUrl: './login.component.html',
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly features = [
    'Module gating per org',
    'Subscription lifecycle',
    'Trial extensions',
    'Platform audit log',
  ];

  email = '';
  password = '';
  loading = signal(false);
  error = signal<string | null>(null);

  // Set once the server confirms the password was right but MFA is enabled on the
  // account — the form then shows a code input instead of resubmitting.
  mfaStep = signal(false);
  mfaCode = '';

  async submit(): Promise<void> {
    if (this.mfaStep() && !this.mfaCode.trim()) return;

    this.loading.set(true);
    this.error.set(null);
    try {
      const result = await this.auth.logIn({ email: this.email, password: this.password, code: this.mfaCode || undefined });
      if (result.mfaRequired) {
        this.mfaStep.set(true);
        return;
      }
      await this.router.navigateByUrl('/dashboard');
    } catch (err) {
      const message =
        err instanceof HttpErrorResponse && typeof err.error?.error === 'string'
          ? err.error.error
          : this.mfaStep() ? 'Invalid authentication code.' : 'Could not sign in.';
      this.error.set(message);
    } finally {
      this.loading.set(false);
    }
  }

  cancelMfaStep(): void {
    this.mfaStep.set(false);
    this.mfaCode = '';
    this.error.set(null);
  }
}
