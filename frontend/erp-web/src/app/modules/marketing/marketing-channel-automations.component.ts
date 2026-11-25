import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { PageHeaderComponent, Breadcrumb } from '../../shared/components/page-header.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ToastService } from '../../core/toast/toast.service';
import { AutomationService, AutomationFlow, AutomationChannel, FlowStatus, CreateFlowRequest } from '../crm/automation/automation.service';

interface ChannelMeta {
  label: string;
  icon: IconName;
  color: string;
  desc: string;
  slug: string;
  defaultTrigger: string;
}

const CHANNEL_META: Record<string, ChannelMeta> = {
  WhatsApp:          { label: 'WhatsApp',          icon: 'chat-bubble-left-right', color: 'bg-green-500',  desc: 'Trigger WhatsApp template messages automatically on CRM events.',  slug: 'whatsapp', defaultTrigger: 'NewConversation' },
  FacebookMessenger: { label: 'Facebook Messenger', icon: 'users',                  color: 'bg-indigo-600', desc: 'Send Facebook Messenger messages automatically on CRM events.',    slug: 'facebook', defaultTrigger: 'NewConversation' },
  Instagram:         { label: 'Instagram',          icon: 'photo',                  color: 'bg-pink-500',   desc: 'Send Instagram DM templates automatically on CRM events.',          slug: 'instagram', defaultTrigger: 'NewConversation' },
};

@Component({
  selector: 'app-marketing-channel-automations',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink,
    ButtonComponent, BadgeComponent, ModalComponent, IconComponent,
    PageHeaderComponent, TableToolbarComponent, SkeletonComponent, EmptyStateComponent,
  ],
  templateUrl: './marketing-channel-automations.component.html',
})
export class MarketingChannelAutomationsComponent implements OnInit {
  private readonly svc = inject(AutomationService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  channel!: AutomationChannel;
  meta!: ChannelMeta;
  breadcrumbs: Breadcrumb[] = [];

  flows = signal<AutomationFlow[]>([]);
  loading = signal(true);
  saving = signal(false);

  search = signal('');
  filterStatus = signal<'' | FlowStatus>('');

  showCreateModal = signal(false);
  createError = signal('');
  createForm = { name: '', description: '' };

  deletingId = signal<string | null>(null);
  showConfirmDelete = signal(false);
  pendingDeleteId = signal<string | null>(null);

  readonly filtered = computed(() => {
    const q = this.search().toLowerCase().trim();
    const s = this.filterStatus();
    return this.flows().filter((f) => {
      if (s && f.status !== s) return false;
      if (q) return f.name.toLowerCase().includes(q) || (f.description?.toLowerCase().includes(q) ?? false);
      return true;
    });
  });

  async ngOnInit(): Promise<void> {
    this.channel = this.route.snapshot.data['channel'] as AutomationChannel;
    this.meta = CHANNEL_META[this.channel] ?? CHANNEL_META['WhatsApp'];
    this.breadcrumbs = [
      { label: 'Marketing', routerLink: '/marketing/campaigns' },
      { label: this.meta.label + ' Automation' },
    ];
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.flows.set(await this.svc.getAll(this.channel));
    } catch {
      this.flows.set([]);
      this.toast.error('Could not load automations.');
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: FlowStatus): BadgeTone {
    if (status === 'Active') return 'success';
    if (status === 'Paused') return 'warning';
    return 'neutral';
  }

  clearFilters(): void {
    this.search.set('');
    this.filterStatus.set('');
  }

  openCreate(): void {
    this.createForm = { name: '', description: '' };
    this.createError.set('');
    this.showCreateModal.set(true);
  }

  async createFlow(): Promise<void> {
    if (!this.createForm.name.trim()) { this.createError.set('Name is required.'); return; }
    this.saving.set(true);
    try {
      const req: CreateFlowRequest = {
        channel: this.channel,
        name: this.createForm.name.trim(),
        description: this.createForm.description.trim() || null,
        trigger: { type: this.meta.defaultTrigger as any },
        steps: [],
        stopOnReply: true,
      };
      const { id } = await this.svc.create(req);
      this.showCreateModal.set(false);
      this.router.navigate([`/marketing/automations/${this.meta.slug}`, id]);
    } catch {
      this.createError.set('Could not create flow — please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  confirmDelete(id: string): void {
    this.pendingDeleteId.set(id);
    this.showConfirmDelete.set(true);
  }

  cancelDelete(): void {
    this.pendingDeleteId.set(null);
    this.showConfirmDelete.set(false);
  }

  async deleteFlow(): Promise<void> {
    const id = this.pendingDeleteId();
    if (!id) return;
    this.deletingId.set(id);
    this.showConfirmDelete.set(false);
    try {
      await this.svc.delete(id);
      this.flows.update((list) => list.filter((f) => f.id !== id));
      this.toast.success('Flow deleted.');
    } catch {
      this.toast.error('Could not delete flow.');
    } finally {
      this.deletingId.set(null);
      this.pendingDeleteId.set(null);
    }
  }

  async toggleStatus(flow: AutomationFlow): Promise<void> {
    const next: FlowStatus = flow.status === 'Active' ? 'Paused' : 'Active';
    try {
      await this.svc.setStatus(flow.id, next);
      this.flows.update((list) => list.map((f) => (f.id === flow.id ? { ...f, status: next } : f)));
      this.toast.success(next === 'Active' ? 'Flow activated.' : 'Flow paused.');
    } catch {
      this.toast.error('Could not update status.');
    }
  }
}
