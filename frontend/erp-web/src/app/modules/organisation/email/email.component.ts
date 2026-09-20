import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Communication, CommunicationStatus, EmailAccount, EmailService, EmailTemplate } from './email.service';

type Tab = 'communications' | 'queue' | 'accounts' | 'templates';

const STATUS_TONES: Record<CommunicationStatus, BadgeTone> = {
  Sent: 'success',
  Failed: 'danger',
};

// Decorative today — see EmailAccount's own comment on why Service/Domain/
// Enable Incoming aren't wired to a real transport yet.
const SERVICE_OPTIONS: SelectOption[] = [
  { value: '', label: 'Custom' },
  { value: 'GMail', label: 'GMail' },
  { value: 'Outlook', label: 'Outlook' },
  { value: 'Yahoo Mail', label: 'Yahoo Mail' },
  { value: 'SendGrid', label: 'SendGrid' },
];

@Component({
  selector: 'app-email',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent,
  ],
  templateUrl: './email.component.html',
})
export class EmailComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly toast = inject(ToastService);

  activeTab = signal<Tab>('communications');

  communications = signal<Communication[]>([]);
  failedCommunications = signal<Communication[]>([]);
  loadingCommunications = signal(true);
  resendingId = signal<string | null>(null);

  readonly serviceOptions = SERVICE_OPTIONS;

  composing = signal(false);
  sendingCompose = signal(false);
  composeForm = { toEmail: '', subject: '', body: '' };

  accounts = signal<EmailAccount[]>([]);
  loadingAccounts = signal(true);
  addingAccount = signal(false);
  savingAccount = signal(false);
  accountForm = { name: '', fromDisplayName: '', service: '', domain: '', enableIncoming: false, enableOutgoing: true };
  accountBusyId = signal<string | null>(null);

  templates = signal<EmailTemplate[]>([]);
  loadingTemplates = signal(true);
  editingCode = signal<string | null>(null);
  editForm = { subject: '', body: '' };
  savingTemplate = signal(false);

  async ngOnInit(): Promise<void> {
    await Promise.all([this.refreshCommunications(), this.refreshFailed(), this.refreshAccounts(), this.refreshTemplates()]);
  }

  selectTab(tab: Tab): void {
    this.activeTab.set(tab);
  }

  private async refreshCommunications(): Promise<void> {
    this.loadingCommunications.set(true);
    try {
      this.communications.set(await this.emailService.getCommunications());
    } finally {
      this.loadingCommunications.set(false);
    }
  }

  private async refreshFailed(): Promise<void> {
    this.failedCommunications.set(await this.emailService.getCommunications('Failed'));
  }

  async resend(communication: Communication): Promise<void> {
    this.resendingId.set(communication.id);
    try {
      await this.emailService.resendCommunication(communication.id);
      await Promise.all([this.refreshCommunications(), this.refreshFailed()]);
      this.toast.success(`Resent to ${communication.toEmail}.`);
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not resend this message.');
    } finally {
      this.resendingId.set(null);
    }
  }

  statusTone(status: CommunicationStatus): BadgeTone {
    return STATUS_TONES[status];
  }

  startCompose(): void {
    this.composing.set(true);
    this.composeForm = { toEmail: '', subject: '', body: '' };
  }

  cancelCompose(): void {
    this.composing.set(false);
  }

  async sendCompose(): Promise<void> {
    if (!this.composeForm.toEmail.trim() || !this.composeForm.subject.trim() || !this.composeForm.body.trim()) return;

    this.sendingCompose.set(true);
    try {
      await this.emailService.compose(this.composeForm.toEmail.trim(), this.composeForm.subject.trim(), this.composeForm.body);
      this.composing.set(false);
      await this.refreshCommunications();
      this.toast.success(`Sent to ${this.composeForm.toEmail.trim()}.`);
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not send this email.');
    } finally {
      this.sendingCompose.set(false);
    }
  }

  private async refreshAccounts(): Promise<void> {
    this.loadingAccounts.set(true);
    try {
      this.accounts.set(await this.emailService.getAccounts());
    } finally {
      this.loadingAccounts.set(false);
    }
  }

  async addAccount(): Promise<void> {
    if (!this.accountForm.name.trim() || !this.accountForm.fromDisplayName.trim()) return;

    this.savingAccount.set(true);
    try {
      await this.emailService.createAccount({
        name: this.accountForm.name.trim(),
        fromDisplayName: this.accountForm.fromDisplayName.trim(),
        service: this.accountForm.service || null,
        domain: this.accountForm.domain.trim() || null,
        enableIncoming: this.accountForm.enableIncoming,
        enableOutgoing: this.accountForm.enableOutgoing,
      });
      this.accountForm = { name: '', fromDisplayName: '', service: '', domain: '', enableIncoming: false, enableOutgoing: true };
      this.addingAccount.set(false);
      await this.refreshAccounts();
      this.toast.success('Email account added.');
    } catch {
      this.toast.error('Could not add this email account.');
    } finally {
      this.savingAccount.set(false);
    }
  }

  async setDefaultAccount(account: EmailAccount): Promise<void> {
    this.accountBusyId.set(account.id);
    try {
      await this.emailService.setDefaultAccount(account.id);
      await this.refreshAccounts();
    } finally {
      this.accountBusyId.set(null);
    }
  }

  async deleteAccount(account: EmailAccount): Promise<void> {
    this.accountBusyId.set(account.id);
    try {
      await this.emailService.deleteAccount(account.id);
      await this.refreshAccounts();
      this.toast.success('Email account deleted.');
    } finally {
      this.accountBusyId.set(null);
    }
  }

  private async refreshTemplates(): Promise<void> {
    this.loadingTemplates.set(true);
    try {
      this.templates.set(await this.emailService.getTemplates());
    } finally {
      this.loadingTemplates.set(false);
    }
  }

  startEditTemplate(template: EmailTemplate): void {
    this.editingCode.set(template.code);
    this.editForm = { subject: template.subject, body: template.body };
  }

  cancelEditTemplate(): void {
    this.editingCode.set(null);
  }

  async saveTemplate(template: EmailTemplate): Promise<void> {
    this.savingTemplate.set(true);
    try {
      await this.emailService.saveTemplate(template.code, this.editForm.subject, this.editForm.body);
      this.editingCode.set(null);
      await this.refreshTemplates();
      this.toast.success('Template saved.');
    } catch {
      this.toast.error('Could not save this template.');
    } finally {
      this.savingTemplate.set(false);
    }
  }

  async resetTemplate(template: EmailTemplate): Promise<void> {
    await this.emailService.resetTemplate(template.code);
    await this.refreshTemplates();
    this.toast.info(`${template.label} reset to default.`);
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
