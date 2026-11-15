import { DatePipe, NgClass } from '@angular/common';
import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { BroadcastCampaign, BroadcastRecipient, BroadcastService } from './broadcast.service';
import { CreateBroadcastModalComponent } from './create-broadcast-modal.component';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral',
  Sending: 'primary',
  Completed: 'success',
  Failed: 'danger',
};

type StatusFilter = 'All' | 'Draft' | 'Sending' | 'Completed' | 'Failed';

const PAGE_SIZE = 10;

@Component({
  selector: 'app-broadcast',
  standalone: true,
  imports: [
    DatePipe, NgClass, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, CreateBroadcastModalComponent,
    EmptyStateComponent, IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './broadcast.component.html',
})
export class BroadcastComponent implements OnInit {
  private readonly broadcastService = inject(BroadcastService);
  private readonly toast = inject(ToastService);

  campaigns = signal<BroadcastCampaign[]>([]);
  loading = signal(true);
  sendingId = signal<string | null>(null);
  retryingId = signal<string | null>(null);
  showCreate = signal(false);
  confirmSendId = signal<string | null>(null);
  viewRecipientsId = signal<string | null>(null);
  recipients = signal<BroadcastRecipient[]>([]);
  recipientsLoading = signal(false);
  recipientFilter = signal<string>('All');
  showAnalytics = signal(false);

  readonly recipientStats = computed(() => {
    const list = this.recipients();
    const sent = list.filter((r) => r.status === 'Sent').length;
    const failed = list.filter((r) => r.status === 'Failed').length;
    const total = list.length;
    return { sent, failed, rate: total ? Math.round((sent / total) * 100) : 0 };
  });

  readonly filteredRecipients = computed(() => {
    const f = this.recipientFilter();
    if (f === 'All') return this.recipients();
    return this.recipients().filter((r) => r.status === f);
  });

  search = signal('');
  statusFilter = signal<StatusFilter>('All');
  currentPage = signal(1);

  readonly statusOptions: StatusFilter[] = ['All', 'Draft', 'Sending', 'Completed', 'Failed'];

  readonly stats = computed(() => {
    const list = this.campaigns();
    return {
      total: list.length,
      completed: list.filter((c) => c.status === 'Completed').length,
      sending: list.filter((c) => c.status === 'Sending').length,
      totalSent: list.reduce((s, c) => s + c.sentCount, 0),
    };
  });

  readonly aggregateAnalytics = computed(() => {
    const list = this.campaigns().filter((c) => c.totalCount > 0);
    if (list.length === 0) return null;
    const totalSent = list.reduce((s, c) => s + c.sentCount, 0);
    const totalFailed = list.reduce((s, c) => s + c.failedCount, 0);
    const totalMessages = list.reduce((s, c) => s + c.totalCount, 0);
    const deliveryRate = totalMessages > 0 ? Math.round((totalSent / totalMessages) * 100) : 0;
    const campaignRows = list
      .map((c) => ({
        name: c.name,
        sent: c.sentCount,
        failed: c.failedCount,
        total: c.totalCount,
        rate: c.totalCount > 0 ? Math.round((c.sentCount / c.totalCount) * 100) : 0,
        status: c.status,
      }))
      .sort((a, b) => b.sent - a.sent)
      .slice(0, 10);
    return { totalSent, totalFailed, totalMessages, deliveryRate, campaignRows };
  });

  readonly filtered = computed(() => {
    const q = this.search().trim().toLowerCase();
    const sf = this.statusFilter();
    return this.campaigns().filter((c) => {
      const matchStatus = sf === 'All' || c.status === sf;
      const matchSearch = !q || c.name.toLowerCase().includes(q) || c.templateName.toLowerCase().includes(q);
      return matchStatus && matchSearch;
    });
  });

  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.filtered().length / PAGE_SIZE)));

  readonly paginated = computed(() => {
    const page = Math.min(this.currentPage(), this.totalPages());
    const start = (page - 1) * PAGE_SIZE;
    return this.filtered().slice(start, start + PAGE_SIZE);
  });

  readonly pageNumbers = computed(() =>
    Array.from({ length: this.totalPages() }, (_, i) => i + 1)
  );

  readonly pageEnd = computed(() =>
    Math.min(this.currentPage() * PAGE_SIZE, this.filtered().length)
  );

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.campaigns.set(await this.broadcastService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  onSearchChange(val: string): void {
    this.search.set(val);
    this.currentPage.set(1);
  }

  onFilterChange(val: StatusFilter): void {
    this.statusFilter.set(val);
    this.currentPage.set(1);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  sentRate(c: BroadcastCampaign): number {
    if (c.totalCount === 0) return 0;
    return Math.round((c.sentCount / c.totalCount) * 100);
  }

  statusAccent(status: string): string {
    const map: Record<string, string> = {
      Draft: 'bg-fg-muted/30',
      Sending: 'bg-primary',
      Completed: 'bg-emerald-500',
      Failed: 'bg-red-500',
    };
    return map[status] ?? 'bg-fg-muted/30';
  }

  async confirmSend(id: string): Promise<void> {
    this.confirmSendId.set(id);
  }

  async send(id: string): Promise<void> {
    this.confirmSendId.set(null);
    this.sendingId.set(id);
    try {
      await this.broadcastService.send(id);
      this.toast.success('Broadcast started — messages are being queued.');
      await this.load();
    } catch {
      this.toast.error('Could not start this broadcast. Please try again.');
    } finally {
      this.sendingId.set(null);
    }
  }

  async retry(id: string): Promise<void> {
    this.retryingId.set(id);
    try {
      await this.broadcastService.retry(id);
      this.toast.success('Retrying failed messages…');
      await this.load();
    } catch {
      this.toast.error('Could not retry this broadcast. Please try again.');
    } finally {
      this.retryingId.set(null);
    }
  }

  async viewRecipients(id: string): Promise<void> {
    this.viewRecipientsId.set(id);
    this.recipientsLoading.set(true);
    try {
      this.recipients.set(await this.broadcastService.getRecipients(id));
    } finally {
      this.recipientsLoading.set(false);
    }
  }

  async onCreated(): Promise<void> {
    this.showCreate.set(false);
    await this.load();
  }
}
