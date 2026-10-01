import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../../shared/components/badge.component';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../../shared/components/empty-state.component';
import { IconComponent } from '../../../../shared/components/icon.component';
import { InputComponent } from '../../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../../shared/components/select.component';
import { SkeletonComponent } from '../../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../../shared/components/stat-card.component';
import { TextareaComponent } from '../../../../shared/components/textarea.component';
import { ToastService } from '../../../../core/toast/toast.service';
import { Communication, CommunicationStatus, EmailService, SavedEmailTemplate } from '../email.service';

const STATUS_TONES: Record<CommunicationStatus, BadgeTone> = {
  Sent: 'success',
  Failed: 'danger',
};

@Component({
  selector: 'app-communications',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent, TextareaComponent,
  ],
  templateUrl: './communications.component.html',
})
export class CommunicationsComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly toast = inject(ToastService);

  communications = signal<Communication[]>([]);
  loading = signal(true);

  sentCount = computed(() => this.communications().filter((c) => c.status === 'Sent').length);
  failedCount = computed(() => this.communications().filter((c) => c.status === 'Failed').length);

  composing = signal(false);
  sendingCompose = signal(false);
  composeForm = { toEmail: '', subject: '', body: '' };

  savedTemplates = signal<SavedEmailTemplate[]>([]);
  selectedTemplateId = '';

  async ngOnInit(): Promise<void> {
    await Promise.all([this.refresh(), this.refreshSavedTemplates()]);
  }

  private async refreshSavedTemplates(): Promise<void> {
    this.savedTemplates.set(await this.emailService.getSavedTemplates());
  }

  templateOptions(): SelectOption[] {
    return [{ value: '', label: 'None' }, ...this.savedTemplates().map((t): SelectOption => ({ value: t.id, label: t.name }))];
  }

  applyTemplate(): void {
    const template = this.savedTemplates().find((t) => t.id === this.selectedTemplateId);
    if (!template) return;

    this.composeForm.subject = template.subject;
    this.composeForm.body = template.body;
  }

  private async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.communications.set(await this.emailService.getCommunications());
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: CommunicationStatus): BadgeTone {
    return STATUS_TONES[status];
  }

  startCompose(): void {
    this.composing.set(true);
    this.composeForm = { toEmail: '', subject: '', body: '' };
    this.selectedTemplateId = '';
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
      await this.refresh();
      this.toast.success(`Sent to ${this.composeForm.toEmail.trim()}.`);
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not send this email.');
    } finally {
      this.sendingCompose.set(false);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
