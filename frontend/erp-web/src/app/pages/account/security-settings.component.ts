import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { MfaEnrollment, MfaService } from '../../core/auth/mfa.service';

type MfaViewState = 'loading' | 'disabled' | 'enrolling' | 'enabled' | 'disabling';

@Component({
  selector: 'app-security-settings',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './security-settings.component.html',
})
export class SecuritySettingsComponent implements OnInit {
  private readonly mfaService = inject(MfaService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Account' }];

  state = signal<MfaViewState>('loading');

  enrollment = signal<MfaEnrollment | null>(null);
  confirmCode = '';
  confirming = signal(false);

  disablePassword = '';
  disabling = signal(false);

  async ngOnInit(): Promise<void> {
    const status = await this.mfaService.getStatus();
    this.state.set(status.enabled ? 'enabled' : 'disabled');
  }

  async startEnroll(): Promise<void> {
    try {
      this.enrollment.set(await this.mfaService.enroll());
      this.state.set('enrolling');
    } catch {
      this.toast.error('Could not start MFA enrollment.');
    }
  }

  cancelEnroll(): void {
    this.enrollment.set(null);
    this.confirmCode = '';
    this.state.set('disabled');
  }

  async confirmEnroll(): Promise<void> {
    this.confirming.set(true);
    try {
      await this.mfaService.confirm(this.confirmCode);
      this.state.set('enabled');
      this.enrollment.set(null);
      this.confirmCode = '';
      this.toast.success('MFA enabled — you\'ll be asked for a code the next time you sign in.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Invalid code — try again.');
    } finally {
      this.confirming.set(false);
    }
  }

  startDisable(): void {
    this.state.set('disabling');
  }

  cancelDisable(): void {
    this.disablePassword = '';
    this.state.set('enabled');
  }

  async confirmDisable(): Promise<void> {
    this.disabling.set(true);
    try {
      await this.mfaService.disable(this.disablePassword);
      this.state.set('disabled');
      this.disablePassword = '';
      this.toast.success('MFA disabled.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Incorrect password.');
    } finally {
      this.disabling.set(false);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
