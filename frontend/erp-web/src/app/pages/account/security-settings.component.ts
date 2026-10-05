import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { IconName } from '../../shared/components/icon.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { QrCodeComponent } from '../../shared/components/qr-code.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { AccountService, UserProfile, UserSession } from '../../core/auth/account.service';
import { MfaEnforcementService } from '../../core/auth/mfa-enforcement.service';
import { MfaEnrollment, MfaService } from '../../core/auth/mfa.service';
import { PasswordChangeEnforcementService } from '../../core/auth/password-change-enforcement.service';
import { NotificationPreference, NotificationService } from '../../core/notifications/notification.service';

const CATEGORY_LABELS: Record<string, string> = {
  LeaveDecision: 'Leave request decisions',
  Recruitment: 'Interview scheduling',
  DeviceAlert: 'Biometric device alerts',
  ReviewReady: 'Performance review submitted',
  GrievanceDecision: 'Concern resolved',
  SalaryRevisionDecision: 'Salary revision decisions',
  SurveyPublished: 'New surveys to complete',
  Announcement: 'Organisation announcements',
};

const CATEGORY_META: Record<string, { icon: IconName; description: string; group: string; classes: string }> = {
  LeaveDecision: {
    icon: 'calendar',
    description: 'When your leave request is approved or rejected',
    group: 'Time & Attendance',
    classes: 'bg-amber-500/10 text-amber-600 dark:text-amber-400',
  },
  Recruitment: {
    icon: 'user-plus',
    description: 'When an interview is scheduled or updated for you',
    group: 'Recruitment',
    classes: 'bg-sky-500/10 text-sky-600 dark:text-sky-400',
  },
  DeviceAlert: {
    icon: 'identification',
    description: 'When a biometric device goes offline or raises an alert',
    group: 'System',
    classes: 'bg-rose-500/10 text-rose-600 dark:text-rose-400',
  },
  ReviewReady: {
    icon: 'star',
    description: 'When a performance review is submitted for your record',
    group: 'Performance',
    classes: 'bg-violet-500/10 text-violet-600 dark:text-violet-400',
  },
  GrievanceDecision: {
    icon: 'briefcase',
    description: 'When a concern or grievance you raised has been resolved',
    group: 'HR & People',
    classes: 'bg-emerald-500/10 text-emerald-700 dark:text-emerald-400',
  },
  SalaryRevisionDecision: {
    icon: 'trending-up',
    description: 'When a salary revision decision is made for you',
    group: 'Performance',
    classes: 'bg-violet-500/10 text-violet-600 dark:text-violet-400',
  },
  SurveyPublished: {
    icon: 'clipboard-list',
    description: 'When a new survey is available for you to complete',
    group: 'General',
    classes: 'bg-primary/10 text-primary',
  },
  Announcement: {
    icon: 'inbox',
    description: 'Organisation-wide announcements posted by your admin',
    group: 'General',
    classes: 'bg-primary/10 text-primary',
  },
};

type MfaViewState =
  | 'loading'
  | 'disabled'
  | 'enrolling'
  | 'backupCodes'
  | 'enabled'
  | 'disabling'
  | 'regenerating';

@Component({
  selector: 'app-security-settings',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, IconComponent, InputComponent,
    PageHeaderComponent, QrCodeComponent, SkeletonComponent,
  ],
  templateUrl: './security-settings.component.html',
})
export class SecuritySettingsComponent implements OnInit {
  private readonly mfaService = inject(MfaService);
  private readonly accountService = inject(AccountService);
  private readonly notificationService = inject(NotificationService);
  private readonly toast = inject(ToastService);
  readonly mfaEnforcement = inject(MfaEnforcementService);
  readonly passwordChangeEnforcement = inject(PasswordChangeEnforcementService);

  readonly breadcrumbs = [{ label: 'Account' }];

  activeTab = signal<'profile' | 'security' | 'sessions' | 'notifications'>('profile');

  readonly tabs: { id: 'profile' | 'security' | 'sessions' | 'notifications'; label: string; icon: IconName }[] = [
    { id: 'profile',       label: 'Profile',       icon: 'user-circle' },
    { id: 'security',      label: 'Security',      icon: 'key'         },
    { id: 'sessions',      label: 'Sessions',      icon: 'laptop'      },
    { id: 'notifications', label: 'Notifications', icon: 'bell'        },
  ];

  state = signal<MfaViewState>('loading');

  changingPassword = signal(false);
  currentPassword = '';
  newPassword = '';

  enrollment = signal<MfaEnrollment | null>(null);
  confirmCode = '';
  confirming = signal(false);

  backupCodes = signal<string[]>([]);
  private backupCodesFromRegenerate = false;

  disablePassword = '';
  disabling = signal(false);

  regeneratePassword = '';
  regenerating = signal(false);

  userProfile = signal<UserProfile | null>(null);
  readonly userInitials = () => {
    const p = this.userProfile();
    if (!p) return '?';
    return ((p.firstName[0] ?? '') + (p.lastName[0] ?? '')).toUpperCase();
  };
  readonly userFullName = () => {
    const p = this.userProfile();
    return p ? `${p.firstName} ${p.lastName}` : '';
  };

  sessionsLoading = signal(true);
  sessions = signal<UserSession[]>([]);
  revokingSessionId = signal<string | null>(null);
  revokingOthers = signal(false);

  notificationPreferencesLoading = signal(true);
  notificationPreferences = signal<NotificationPreference[]>([]);
  togglingCategory = signal<string | null>(null);
  readonly categoryLabels = CATEGORY_LABELS;
  readonly categoryMeta = CATEGORY_META;

  readonly groupedPreferences = computed(() => {
    const groups = new Map<string, NotificationPreference[]>();
    const order: string[] = [];
    for (const pref of this.notificationPreferences()) {
      const group = CATEGORY_META[pref.category]?.group ?? 'Other';
      if (!groups.has(group)) {
        groups.set(group, []);
        order.push(group);
      }
      groups.get(group)!.push(pref);
    }
    return order.map((g) => ({ group: g, items: groups.get(g)! }));
  });

  async ngOnInit(): Promise<void> {
    // mfaService.getStatus() resolved first and on its own: this page is the one
    // place that can clear an MFA-setup or temporary-password block, so a 403 from
    // some unrelated, non-exempt endpoint (sessions, notification preferences)
    // must never stop the password/MFA controls above from rendering.
    const status = await this.mfaService.getStatus();
    this.state.set(status.enabled ? 'enabled' : 'disabled');
    if (status.requiredByOrganisation) this.mfaEnforcement.setupRequired.set(true);

    await Promise.allSettled([
      this.loadSessions(),
      this.loadNotificationPreferences(),
      this.accountService.getProfile().then((p) => this.userProfile.set(p)).catch(() => {}),
    ]);
  }

  private async loadNotificationPreferences(): Promise<void> {
    this.notificationPreferences.set(await this.notificationService.getPreferences());
    this.notificationPreferencesLoading.set(false);
  }

  async toggleNotificationPreference(preference: NotificationPreference): Promise<void> {
    this.togglingCategory.set(preference.category);
    const nextEnabled = !preference.enabled;
    try {
      await this.notificationService.setPreference(preference.category, nextEnabled);
      this.notificationPreferences.update((list) =>
        list.map((p) => (p.category === preference.category ? { ...p, enabled: nextEnabled } : p)),
      );
    } catch {
      this.toast.error('Could not update this preference.');
    } finally {
      this.togglingCategory.set(null);
    }
  }

  private async loadSessions(): Promise<void> {
    this.sessions.set(await this.accountService.getSessions());
    this.sessionsLoading.set(false);
  }

  async revokeSession(session: UserSession): Promise<void> {
    this.revokingSessionId.set(session.id);
    try {
      await this.accountService.revokeSession(session.id);
      this.sessions.update((list) => list.filter((s) => s.id !== session.id));
      this.toast.success('Session signed out.');
    } catch {
      this.toast.error('Could not sign out that session.');
    } finally {
      this.revokingSessionId.set(null);
    }
  }

  async revokeOtherSessions(): Promise<void> {
    this.revokingOthers.set(true);
    try {
      await this.accountService.revokeOtherSessions();
      this.sessions.update((list) => list.filter((s) => s.isCurrent));
      this.toast.success('Signed out of all other sessions.');
    } catch {
      this.toast.error('Could not sign out other sessions.');
    } finally {
      this.revokingOthers.set(false);
    }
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
      const { backupCodes } = await this.mfaService.confirm(this.confirmCode);
      this.backupCodes.set(backupCodes);
      this.backupCodesFromRegenerate = false;
      this.enrollment.set(null);
      this.confirmCode = '';
      this.state.set('backupCodes');
      this.mfaEnforcement.setupRequired.set(false);
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Invalid code — try again.');
    } finally {
      this.confirming.set(false);
    }
  }

  acknowledgeBackupCodes(): void {
    this.backupCodes.set([]);
    this.state.set('enabled');
    this.toast.success(
      this.backupCodesFromRegenerate
        ? 'New backup codes saved — the old ones no longer work.'
        : 'MFA enabled — you\'ll be asked for a code the next time you sign in.',
    );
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

  startRegenerate(): void {
    this.state.set('regenerating');
  }

  cancelRegenerate(): void {
    this.regeneratePassword = '';
    this.state.set('enabled');
  }

  async confirmRegenerate(): Promise<void> {
    this.regenerating.set(true);
    try {
      const { backupCodes } = await this.mfaService.regenerateBackupCodes(this.regeneratePassword);
      this.backupCodes.set(backupCodes);
      this.backupCodesFromRegenerate = true;
      this.regeneratePassword = '';
      this.state.set('backupCodes');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Incorrect password.');
    } finally {
      this.regenerating.set(false);
    }
  }

  async changePassword(): Promise<void> {
    this.changingPassword.set(true);
    try {
      await this.accountService.changePassword(this.currentPassword, this.newPassword);
      this.currentPassword = '';
      this.newPassword = '';
      this.passwordChangeEnforcement.changeRequired.set(false);
      this.toast.success('Password changed.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Incorrect current password.');
    } finally {
      this.changingPassword.set(false);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
