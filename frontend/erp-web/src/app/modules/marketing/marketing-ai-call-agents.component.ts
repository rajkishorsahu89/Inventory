import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { CallAgent, CallAgentService, CallAgentStatus, CallDirection } from '../crm/automation/ai-call-agent.service';

@Component({
  selector: 'app-marketing-ai-call-agents',
  standalone: true,
  imports: [
    FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent, TableToolbarComponent,
  ],
  templateUrl: './marketing-ai-call-agents.component.html',
})
export class MarketingAiCallAgentsComponent implements OnInit {
  private readonly svc = inject(CallAgentService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);
  agents = signal<CallAgent[]>([]);
  search = signal('');

  showCreateModal = signal(false);
  createError = signal('');
  createForm: { name: string; description: string; direction: CallDirection } = {
    name: '',
    description: '',
    direction: 'Outbound',
  };

  showConfirmDelete = signal(false);
  pendingDeleteId = signal<string | null>(null);
  deletingId = signal<string | null>(null);

  showConfirmStatus = signal(false);
  pendingStatusAgent = signal<CallAgent | null>(null);
  filterStatus = signal<CallAgentStatus | ''>('');

  readonly filtered = computed(() => {
    const q = this.search().toLowerCase().trim();
    const s = this.filterStatus();
    return this.agents().filter((a) => {
      if (s && a.status !== s) return false;
      if (q) return a.name.toLowerCase().includes(q) || (a.description?.toLowerCase().includes(q) ?? false);
      return true;
    });
  });

  readonly hasActiveFilters = computed(() => !!this.search() || !!this.filterStatus());

  clearFilters(): void {
    this.search.set('');
    this.filterStatus.set('');
  }

  readonly breadcrumbs = [
    { label: 'Marketing', routerLink: '/marketing/campaigns' },
    { label: 'AI Call Agents' },
  ];

  statusTone(status: CallAgentStatus): BadgeTone {
    if (status === 'Active') return 'success';
    if (status === 'Paused') return 'warning';
    return 'neutral';
  }

  goalLabel(agent: CallAgent): string {
    switch (agent.goal) {
      case 'BookAppointment': return 'Book appointment';
      case 'QualifyLead': return 'Qualify lead';
      case 'FollowUp': return 'Follow-up call';
      case 'Survey': return 'Survey';
      default: return agent.goal;
    }
  }

  openCreate(): void {
    this.createForm = { name: '', description: '', direction: 'Outbound' };
    this.createError.set('');
    this.showCreateModal.set(true);
  }

  async createAgent(): Promise<void> {
    if (!this.createForm.name.trim()) { this.createError.set('Name is required.'); return; }
    this.saving.set(true);
    try {
      await this.svc.create({
        name: this.createForm.name.trim(),
        description: this.createForm.description.trim() || null,
        direction: this.createForm.direction,
        goal: 'QualifyLead',
        agentVoice: 'female-en-us',
        agentPersonaName: 'Aria',
        greeting: `Hi, this is Aria calling on behalf of your team. Is this a good time to talk?`,
        maxAttempts: 3,
        retryIntervalHours: 24,
        callWindowStart: '09:00',
        callWindowEnd: '17:00',
      });
      this.toast.success('AI call agent created.');
      this.showCreateModal.set(false);
      await this.load();
    } catch {
      this.createError.set('Could not create agent — please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  confirmToggleStatus(agent: CallAgent): void {
    this.pendingStatusAgent.set(agent);
    this.showConfirmStatus.set(true);
  }

  cancelToggleStatus(): void {
    this.pendingStatusAgent.set(null);
    this.showConfirmStatus.set(false);
  }

  async doToggleStatus(): Promise<void> {
    const agent = this.pendingStatusAgent();
    if (!agent) return;
    const next: CallAgentStatus = agent.status === 'Active' ? 'Paused' : 'Active';
    this.showConfirmStatus.set(false);
    try {
      await this.svc.setStatus(agent.id, next);
      this.agents.update((list) => list.map((a) => (a.id === agent.id ? { ...a, status: next } : a)));
      this.toast.success(next === 'Active' ? 'Agent activated.' : 'Agent paused.');
    } catch {
      this.toast.error('Could not update agent status.');
    } finally {
      this.pendingStatusAgent.set(null);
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

  async deleteAgent(): Promise<void> {
    const id = this.pendingDeleteId();
    if (!id) return;
    this.deletingId.set(id);
    this.showConfirmDelete.set(false);
    try {
      await this.svc.delete(id);
      this.agents.update((list) => list.filter((a) => a.id !== id));
      this.toast.success('Agent deleted.');
    } catch {
      this.toast.error('Could not delete agent.');
    } finally {
      this.deletingId.set(null);
      this.pendingDeleteId.set(null);
    }
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.agents.set(await this.svc.getAll());
    } catch {
      this.agents.set([]);
    } finally {
      this.loading.set(false);
    }
  }

  async ngOnInit(): Promise<void> {
    await this.load();
  }
}
