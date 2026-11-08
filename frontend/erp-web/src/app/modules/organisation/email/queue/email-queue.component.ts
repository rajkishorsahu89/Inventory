import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../../shared/components/stat-card.component';
import { ToastService } from '../../../../core/toast/toast.service';
import { Communication, EmailService } from '../email.service';

@Component({
  selector: 'app-email-queue',
  standalone: true,
  imports: [DatePipe, ButtonComponent, CardComponent, EmptyStateComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './email-queue.component.html',
})
export class EmailQueueComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly toast = inject(ToastService);

  failed = signal<Communication[]>([]);
  loading = signal(true);
  resendingId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const result = await this.emailService.getCommunications({ status: 'Failed', pageSize: 100 });
      this.failed.set(result.items);
    } finally {
      this.loading.set(false);
    }
  }

  async resend(communication: Communication): Promise<void> {
    this.resendingId.set(communication.id);
    try {
      await this.emailService.resendCommunication(communication.id);
      await this.refresh();
      this.toast.success(`Resent to ${communication.toEmail}.`);
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not resend this message.');
    } finally {
      this.resendingId.set(null);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
