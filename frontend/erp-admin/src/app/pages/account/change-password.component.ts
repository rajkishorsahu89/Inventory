import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { StaffService } from '../../core/staff/staff.service';
import { StaffSession, StaffSessionService } from '../../core/staff/staff-session.service';

@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [DatePipe, FormsModule],
  templateUrl: './change-password.component.html',
})
export class ChangePasswordComponent implements OnInit {
  private readonly staffService = inject(StaffService);
  private readonly sessionService = inject(StaffSessionService);

  currentPassword = '';
  newPassword = '';
  saving = signal(false);
  error = signal<string | null>(null);
  success = signal(false);

  sessionsLoading = signal(true);
  sessions = signal<StaffSession[]>([]);
  revokingSessionId = signal<string | null>(null);
  revokingOthers = signal(false);

  async ngOnInit(): Promise<void> {
    await this.loadSessions();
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
}
