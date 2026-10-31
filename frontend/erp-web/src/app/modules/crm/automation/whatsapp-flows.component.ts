import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AutomationFlow, AutomationService, FlowStatus } from './automation.service';
import { BadgeTone } from '../../../shared/components/badge.component';

@Component({
  selector: 'app-whatsapp-flows',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent, TableToolbarComponent,
  ],
  templateUrl: './whatsapp-flows.component.html',
})
export class WhatsappFlowsComponent implements OnInit {
  private readonly svc = inject(AutomationService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);
  flows = signal<AutomationFlow[]>([]);
  search = signal('');
  filterStatus = signal<FlowStatus | ''>('');

  showCreateModal = signal(false);
  createError = signal('');
  createForm = { name: '', description: '' };

  showConfirmDelete = signal(false);
  pendingDeleteId = signal<string | null>(null);
  deletingId = signal<string | null>(null);

  showConfirmStatus = signal(false);
  pendingStatusFlow = signal<AutomationFlow | null>(null);

  readonly filtered = computed(() => {
    const q = this.search().toLowerCase().trim();
    const s = this.filterStatus();
    return this.flows().filter((f) => {
      if (s && f.status !== s) return false;
      if (q) return f.name.toLowerCase().includes(q) || (f.description?.toLowerCase().includes(q) ?? false);
      return true;
    });
  });

  readonly hasActiveFilters = computed(() => !!this.search() || !!this.filterStatus());

  clearFilters(): void {
    this.search.set('');
    this.filterStatus.set('');
  }

  readonly breadcrumbs = [
    { label: 'CRM', routerLink: '/crm/dashboard' },
    { label: 'WhatsApp Automation' },
  ];

  triggerLabel(flow: AutomationFlow): string {
    switch (flow.trigger.type) {
      case 'NewConversation': return 'New conversation';
      case 'KeywordReceived': return `Keyword: "${flow.trigger.keyword ?? ''}"`;
      case 'StageChanged': return 'Stage changed';
      case 'NoReply': return `No reply ${flow.trigger.noReplyHours ?? 1}h`;
      case 'BusinessHoursStart': return 'Business hours start';
      case 'BusinessHoursEnd': return 'Business hours end';
      case 'LeadAssigned': return 'Lead assigned';
      case 'Manual': return 'Manual trigger';
      default: return flow.trigger.type;
    }
  }

  statusTone(status: FlowStatus): BadgeTone {
    if (status === 'Active') return 'success';
    if (status === 'Paused') return 'warning';
    return 'neutral';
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
      await this.svc.create({
        channel: 'WhatsApp',
        name: this.createForm.name.trim(),
        description: this.createForm.description.trim() || null,
        trigger: { type: 'NewConversation' },
        steps: [],
        stopOnReply: true,
      });
      this.toast.success('Flow created.');
      this.showCreateModal.set(false);
      await this.load();
    } catch {
      this.createError.set('Could not create flow — please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  confirmToggleStatus(flow: AutomationFlow): void {
    this.pendingStatusFlow.set(flow);
    this.showConfirmStatus.set(true);
  }

  cancelToggleStatus(): void {
    this.pendingStatusFlow.set(null);
    this.showConfirmStatus.set(false);
  }

  async doToggleStatus(): Promise<void> {
    const flow = this.pendingStatusFlow();
    if (!flow) return;
    const next: FlowStatus = flow.status === 'Active' ? 'Paused' : 'Active';
    this.showConfirmStatus.set(false);
    try {
      await this.svc.setStatus(flow.id, next);
      this.flows.update((list) => list.map((f) => (f.id === flow.id ? { ...f, status: next } : f)));
      this.toast.success(next === 'Active' ? 'Flow activated.' : 'Flow paused.');
    } catch {
      this.toast.error('Could not update flow status.');
    } finally {
      this.pendingStatusFlow.set(null);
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

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.flows.set(await this.svc.getAll('WhatsApp'));
    } catch {
      this.flows.set([]);
    } finally {
      this.loading.set(false);
    }
  }

  async ngOnInit(): Promise<void> {
    await this.load();
  }
}
