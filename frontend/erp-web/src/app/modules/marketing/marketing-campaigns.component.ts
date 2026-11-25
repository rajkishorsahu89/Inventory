import { DatePipe, NgClass } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { CampaignRecipient, MarketingCampaign, MarketingService } from './marketing.service';
import { MarketingCreateCampaignModalComponent } from './marketing-create-campaign-modal.component';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral',
  Sending: 'primary',
  Completed: 'success',
  Failed: 'danger',
};

type StatusFilter = 'All' | 'Draft' | 'Sending' | 'Completed' | 'Failed';

const PAGE_SIZE = 15;

@Component({
  selector: 'app-marketing-campaigns',
  standalone: true,
  imports: [
    DatePipe, NgClass, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent,
    MarketingCreateCampaignModalComponent,
    EmptyStateComponent, IconComponent, ModalComponent, PageHeaderComponent,
    SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './marketing-campaigns.component.html',
})
export class MarketingCampaignsComponent implements OnInit {
  private readonly service = inject(MarketingService);
  private readonly toast = inject(ToastService);

  campaigns = signal<MarketingCampaign[]>([]);
  loading = signal(true);
  launchingId = signal<string | null>(null);
  retryingId = signal<string | null>(null);
  showCreate = signal(false);
  confirmLaunchId = signal<string | null>(null);
  viewRecipientsId = signal<string | null>(null);
  recipients = signal<CampaignRecipient[]>([]);
  recipientsLoading = signal(false);
  recipientFilter = signal<string>('All');
  showAnalytics = signal(false);

  search = signal('');
  statusFilter = signal<StatusFilter>('All');
  currentPage = signal(1);

  readonly statusOptions: StatusFilter[] = ['All', 'Draft', 'Sending', 'Completed', 'Failed'];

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

  readonly pageNumbers = computed(() => Array.from({ length: this.totalPages() }, (_, i) => i + 1));
  readonly pageEnd = computed(() => Math.min(this.currentPage() * PAGE_SIZE, this.filtered().length));

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.campaigns.set(await this.service.getCampaigns());
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  sentRate(c: MarketingCampaign): number {
    return c.totalCount > 0 ? Math.round((c.sentCount / c.totalCount) * 100) : 0;
  }

  onSearchChange(val: string): void {
    this.search.set(val);
    this.currentPage.set(1);
  }

  onFilterChange(val: StatusFilter): void {
    this.statusFilter.set(val);
    this.currentPage.set(1);
  }

  async confirmLaunch(id: string): Promise<void> {
    this.confirmLaunchId.set(id);
  }

  async launch(id: string): Promise<void> {
    this.confirmLaunchId.set(null);
    this.launchingId.set(id);
    try {
      await this.service.launchCampaign(id);
      this.toast.success('Campaign started — messages are being queued.');
      await this.load();
    } catch {
      this.toast.error('Could not start this campaign. Please try again.');
    } finally {
      this.launchingId.set(null);
    }
  }

  async retry(id: string): Promise<void> {
    this.retryingId.set(id);
    try {
      await this.service.retryCampaign(id);
      this.toast.success('Retrying failed messages…');
      await this.load();
    } catch {
      this.toast.error('Could not retry this campaign. Please try again.');
    } finally {
      this.retryingId.set(null);
    }
  }

  async viewRecipients(id: string): Promise<void> {
    this.viewRecipientsId.set(id);
    this.recipientsLoading.set(true);
    this.recipientFilter.set('All');
    try {
      this.recipients.set(await this.service.getCampaignRecipients(id));
    } finally {
      this.recipientsLoading.set(false);
    }
  }

  async onCreated(): Promise<void> {
    this.showCreate.set(false);
    await this.load();
  }
}
