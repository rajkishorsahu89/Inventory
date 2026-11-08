import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../../shared/components/badge.component';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { TableToolbarComponent } from '../../../../shared/components/table-toolbar.component';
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

const PAGE_SIZE = 25;

type DatePreset = 'all' | 'today' | '7d' | '30d' | 'custom';

function toIsoDate(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-communications',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent, TextareaComponent,
  ],
  templateUrl: './communications.component.html',
})
export class CommunicationsComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly toast = inject(ToastService);

  communications = signal<Communication[]>([]);
  loading = signal(true);
  total = signal(0);
  currentPage = signal(1);
  readonly pageSize = PAGE_SIZE;

  searchQuery = signal('');
  datePreset = signal<DatePreset>('all');
  fromDate = signal('');
  toDate = signal('');

  private searchTimer: ReturnType<typeof setTimeout> | null = null;

  readonly presets: { value: DatePreset; label: string }[] = [
    { value: 'all', label: 'All' },
    { value: 'today', label: 'Today' },
    { value: '7d', label: '7 days' },
    { value: '30d', label: '30 days' },
    { value: 'custom', label: 'Custom' },
  ];

  sentCount = computed(() => this.communications().filter((c) => c.status === 'Sent').length);
  failedCount = computed(() => this.communications().filter((c) => c.status === 'Failed').length);
  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.total() / PAGE_SIZE)));
  readonly rangeStart = computed(() => this.total() === 0 ? 0 : (this.currentPage() - 1) * PAGE_SIZE + 1);
  readonly rangeEnd = computed(() => Math.min(this.currentPage() * PAGE_SIZE, this.total()));
  readonly hasActiveFilters = computed(() => !!this.searchQuery().trim() || this.datePreset() !== 'all');

  readonly pageNumbers = computed(() => {
    const total = this.totalPages();
    const current = this.currentPage();
    if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1) as (number | null)[];
    const pages: (number | null)[] = [];
    pages.push(1);
    if (current > 3) pages.push(null);
    for (let p = Math.max(2, current - 1); p <= Math.min(total - 1, current + 1); p++) pages.push(p);
    if (current < total - 2) pages.push(null);
    pages.push(total);
    return pages;
  });

  composing = signal(false);
  sendingCompose = signal(false);
  composeForm = { toEmail: '', subject: '', body: '' };

  savedTemplates = signal<SavedEmailTemplate[]>([]);
  selectedTemplateId = '';

  async ngOnInit(): Promise<void> {
    await Promise.all([this.fetch(), this.refreshSavedTemplates()]);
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

  selectPreset(preset: DatePreset): void {
    this.datePreset.set(preset);
    if (preset === 'all') {
      this.fromDate.set('');
      this.toDate.set('');
      this.currentPage.set(1);
      this.fetch();
      return;
    }
    const today = new Date();
    if (preset === 'today') {
      const d = toIsoDate(today);
      this.fromDate.set(d);
      this.toDate.set(d);
    } else if (preset === '7d') {
      const from = new Date(today); from.setDate(from.getDate() - 6);
      this.fromDate.set(toIsoDate(from));
      this.toDate.set(toIsoDate(today));
    } else if (preset === '30d') {
      const from = new Date(today); from.setDate(from.getDate() - 29);
      this.fromDate.set(toIsoDate(from));
      this.toDate.set(toIsoDate(today));
    }
    // custom: leave dates as-is for user to edit
  }

  onCustomDateChange(): void {
    this.datePreset.set('custom');
  }

  async applyFilters(): Promise<void> {
    this.currentPage.set(1);
    await this.fetch();
  }

  async clearFilters(): Promise<void> {
    this.searchQuery.set('');
    this.fromDate.set('');
    this.toDate.set('');
    this.datePreset.set('all');
    this.currentPage.set(1);
    await this.fetch();
  }

  async goToPage(page: number): Promise<void> {
    if (page < 1 || page > this.totalPages()) return;
    this.currentPage.set(page);
    await this.fetch();
  }

  private async fetch(): Promise<void> {
    this.loading.set(true);
    try {
      const from = this.fromDate() ? new Date(this.fromDate()).toISOString() : undefined;
      const to = this.toDate()
        ? new Date(new Date(this.toDate()).setHours(23, 59, 59, 999)).toISOString()
        : undefined;
      const result = await this.emailService.getCommunications({
        search: this.searchQuery().trim() || undefined,
        from,
        to,
        page: this.currentPage(),
        pageSize: this.pageSize,
      });
      this.communications.set(result.items);
      this.total.set(result.totalCount);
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
      await this.fetch();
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
