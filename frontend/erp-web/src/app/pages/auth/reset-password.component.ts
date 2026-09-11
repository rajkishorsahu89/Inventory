import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { PasswordResetService } from '../../core/auth/password-reset.service';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, InputComponent],
  templateUrl: './reset-password.component.html',
})
export class ResetPasswordComponent implements OnInit {
  private readonly passwordResetService = inject(PasswordResetService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  email = '';
  token = '';
  newPassword = '';
  loading = signal(false);
  error = signal('');
  linkMissing = signal(false);

  ngOnInit(): void {
    const params = this.route.snapshot.queryParamMap;
    this.email = params.get('email') ?? '';
    this.token = params.get('token') ?? '';
    this.linkMissing.set(!this.email || !this.token);
  }

  async submit(): Promise<void> {
    if (!this.newPassword) return;

    this.loading.set(true);
    this.error.set('');
    try {
      await this.passwordResetService.confirmReset(this.email, this.token, this.newPassword);
      this.router.navigate(['/login']);
    } catch (err) {
      const message =
        err instanceof HttpErrorResponse && typeof err.error?.error === 'string'
          ? err.error.error
          : 'Could not reset your password.';
      this.error.set(message);
    } finally {
      this.loading.set(false);
    }
  }
}
