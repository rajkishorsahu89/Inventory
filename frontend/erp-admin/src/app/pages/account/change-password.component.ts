import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { StaffService } from '../../core/staff/staff.service';
import { StaffSession, StaffSessionService } from '../../core/staff/staff-session.service';
import { MfaEnrollment, MfaService } from '../../core/staff/mfa.service';
import { ButtonComponent } from '../../shared/button.component';
import { InputComponent } from '../../shared/input.component';

type MfaViewState =
  | 'loading'
  | 'disabled'
  | 'enrolling'
  | 'backupCodes'
  | 'enabled'
  | 'disabling'
  | 'regenerating';

@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [DatePipe, FormsModule, ButtonComponent, InputComponent],
  templateUrl: './change-password.component.html',
})
export class ChangePasswordComponent implements OnInit {
  private readonly staffService = inject(StaffService);
  private readonly sessionService = inject(StaffSessionService);
  private readonly mfaService = inject(MfaService);

  currentPassword = '';
  newPassword = '';
  saving = signal(false);
  error = signal<string | null>(null);
  success = signal(false);

  sessionsLoading = signal(true);
  sessions = signal<StaffSession[]>([]);
  revokingSessionId = signal<string | null>(null);
  revokingOthers = signal(false);

  mfaState = signal<MfaViewState>('loading');
  mfaError = signal<string | null>(null);

  enrollment = signal<MfaEnrollment | null>(null);
  confirmCode = '';
  confirming = signal(false);

  backupCodes = signal<string[]>([]);

  disablePassword = '';
  disabling = signal(false);

  regeneratePassword = '';
  regenerating = signal(false);

  async ngOnInit(): Promise<void> {
    await Promise.all([this.loadSessions(), this.loadMfaStatus()]);
  }

  private async loadMfaStatus(): Promise<void> {
    const status = await this.mfaService.getStatus();
    this.mfaState.set(status.enabled ? 'enabled' : 'disabled');
  }

  private async loadSessions(): Promise<void> {
    this.sessionsLoading.set(true);
    try {
      this.sessions.set(await this.sessionService.getSessions());
    } finally {
      this.sessionsLoading.set(false);
    }
  }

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

  async revokeSession(session: StaffSession): Promise<void> {
    this.revokingSessionId.set(session.id);
    try {
      await this.sessionService.revokeSession(session.id);
      this.sessions.update((list) => list.filter((s) => s.id !== session.id));
    } finally {
      this.revokingSessionId.set(null);
    }
  }

  async revokeOtherSessions(): Promise<void> {
    this.revokingOthers.set(true);
    try {
      await this.sessionService.revokeOtherSessions();
      this.sessions.update((list) => list.filter((s) => s.isCurrent));
    } finally {
      this.revokingOthers.set(false);
    }
  }

  async startEnroll(): Promise<void> {
    this.mfaError.set(null);
    try {
      this.enrollment.set(await this.mfaService.enroll());
      this.mfaState.set('enrolling');
    } catch {
      this.mfaError.set('Could not start MFA enrollment.');
    }
  }

  cancelEnroll(): void {
    this.enrollment.set(null);
    this.confirmCode = '';
    this.mfaState.set('disabled');
  }

  async confirmEnroll(): Promise<void> {
    this.confirming.set(true);
    this.mfaError.set(null);
    try {
      const { backupCodes } = await this.mfaService.confirm(this.confirmCode);
      this.backupCodes.set(backupCodes);
      this.enrollment.set(null);
      this.confirmCode = '';
      this.mfaState.set('backupCodes');
    } catch (err) {
      this.mfaError.set(this.extractErrorMessage(err) ?? 'Invalid code — try again.');
    } finally {
      this.confirming.set(false);
    }
  }

  acknowledgeBackupCodes(): void {
    this.backupCodes.set([]);
    this.mfaState.set('enabled');
  }

  startDisable(): void {
    this.mfaError.set(null);
    this.mfaState.set('disabling');
  }

  cancelDisable(): void {
    this.disablePassword = '';
    this.mfaState.set('enabled');
  }

  async confirmDisable(): Promise<void> {
    this.disabling.set(true);
    this.mfaError.set(null);
    try {
      await this.mfaService.disable(this.disablePassword);
      this.mfaState.set('disabled');
      this.disablePassword = '';
    } catch (err) {
      this.mfaError.set(this.extractErrorMessage(err) ?? 'Incorrect password.');
    } finally {
      this.disabling.set(false);
    }
  }

  startRegenerate(): void {
    this.mfaError.set(null);
    this.mfaState.set('regenerating');
  }

  cancelRegenerate(): void {
    this.regeneratePassword = '';
    this.mfaState.set('enabled');
  }

  async confirmRegenerate(): Promise<void> {
    this.regenerating.set(true);
    this.mfaError.set(null);
    try {
      const { backupCodes } = await this.mfaService.regenerateBackupCodes(this.regeneratePassword);
      this.backupCodes.set(backupCodes);
      this.regeneratePassword = '';
      this.mfaState.set('backupCodes');
    } catch (err) {
      this.mfaError.set(this.extractErrorMessage(err) ?? 'Incorrect password.');
    } finally {
      this.regenerating.set(false);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
