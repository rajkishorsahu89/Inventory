import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import {
  AgentVoice,
  CallAgent,
  CallAgentService,
  CallAgentStatus,
  CallGoal,
  CallLog,
  CallLogStatus,
  CallOutcome,
} from './ai-call-agent.service';

type EditorTab = 'config' | 'logs';

@Component({
  selector: 'app-ai-call-agent-editor',
  standalone: true,
  imports: [
    DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, IconComponent, ModalComponent,
    PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './ai-call-agent-editor.component.html',
})
export class AiCallAgentEditorComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly svc = inject(CallAgentService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);
  logsLoading = signal(false);
  agent = signal<CallAgent | null>(null);
  logs = signal<CallLog[]>([]);
  activeTab = signal<EditorTab>('config');
  dirty = signal(false);
  expandedLogId = signal<string | null>(null);
  showConfirmStatus = signal(false);

  // Editable config
  agentName = signal('');
  agentDescription = signal('');
  agentPersonaName = signal('');
  agentVoice = signal<AgentVoice>('female-en-us');
  goal = signal<CallGoal>('QualifyLead');
  greeting = signal('');
  maxAttempts = signal(3);
  retryIntervalHours = signal(24);
  callWindowStart = signal('09:00');
  callWindowEnd = signal('17:00');

  readonly breadcrumbs = computed(() => [
    { label: 'CRM', routerLink: '/crm/dashboard' },
    { label: 'AI Call Agents', routerLink: '/crm/automation/ai-calls' },
    { label: this.agentName() || 'Agent Config' },
  ]);

  readonly voiceOptions: { value: AgentVoice; label: string }[] = [
    { value: 'female-en-us', label: 'Aria — Female, US English' },
    { value: 'male-en-us', label: 'James — Male, US English' },
    { value: 'female-en-gb', label: 'Sophie — Female, British English' },
    { value: 'male-en-gb', label: 'Oliver — Male, British English' },
    { value: 'female-en-au', label: 'Emma — Female, Australian English' },
    { value: 'male-en-au', label: 'Liam — Male, Australian English' },
  ];

  readonly goalOptions: { value: CallGoal; label: string; description: string }[] = [
    { value: 'BookAppointment', label: 'Book Appointment', description: 'Schedules a meeting or demo with the lead' },
    { value: 'QualifyLead', label: 'Qualify Lead', description: 'Asks qualifying questions and scores the lead' },
    { value: 'FollowUp', label: 'Follow-up', description: 'Follows up on a previous interaction' },
    { value: 'Survey', label: 'Survey', description: 'Conducts a short satisfaction survey' },
  ];

  statusTone(status: CallAgentStatus): BadgeTone {
    if (status === 'Active') return 'success';
    if (status === 'Paused') return 'warning';
    return 'neutral';
  }

  logStatusTone(status: CallLogStatus): BadgeTone {
    if (status === 'Completed') return 'success';
    if (status === 'InProgress') return 'primary';
    if (status === 'NoAnswer' || status === 'Busy') return 'warning';
    if (status === 'Failed') return 'danger';
    return 'neutral';
  }

  outcomeTone(outcome: CallOutcome): BadgeTone {
    if (outcome === 'AppointmentBooked' || outcome === 'Qualified') return 'success';
    if (outcome === 'CallbackRequested') return 'warning';
    if (outcome === 'NotInterested') return 'danger';
    return 'neutral';
  }

  outcomeLabel(outcome: CallOutcome): string {
    switch (outcome) {
      case 'AppointmentBooked': return 'Booked';
      case 'Qualified': return 'Qualified';
      case 'NotInterested': return 'Not interested';
      case 'CallbackRequested': return 'Callback';
      case 'Voicemail': return 'Voicemail';
      case 'NoOutcome': return '—';
      default: return outcome;
    }
  }

  formatDuration(seconds: number): string {
    if (seconds < 60) return `${seconds}s`;
    const m = Math.floor(seconds / 60);
    const s = seconds % 60;
    return s > 0 ? `${m}m ${s}s` : `${m}m`;
  }

  markDirty(): void {
    this.dirty.set(true);
  }

  toggleTranscript(logId: string): void {
    this.expandedLogId.set(this.expandedLogId() === logId ? null : logId);
  }

  switchTab(tab: EditorTab): void {
    this.activeTab.set(tab);
    if (tab === 'logs' && this.logs().length === 0) {
      this.loadLogs();
    }
  }

  async loadLogs(): Promise<void> {
    const a = this.agent();
    if (!a) return;
    this.logsLoading.set(true);
    try {
      this.logs.set(await this.svc.getLogs(a.id));
    } catch {
      this.logs.set([]);
    } finally {
      this.logsLoading.set(false);
    }
  }

  async save(): Promise<void> {
    if (!this.agentName().trim()) { this.toast.error('Agent name is required.'); return; }
    if (!this.greeting().trim()) { this.toast.error('Greeting script is required.'); return; }
    const a = this.agent();
    if (!a) return;
    this.saving.set(true);
    try {
      await this.svc.update(a.id, {
        name: this.agentName(),
        description: this.agentDescription() || null,
        agentPersonaName: this.agentPersonaName(),
        agentVoice: this.agentVoice(),
        goal: this.goal(),
        greeting: this.greeting(),
        maxAttempts: this.maxAttempts(),
        retryIntervalHours: this.retryIntervalHours(),
        callWindowStart: this.callWindowStart(),
        callWindowEnd: this.callWindowEnd(),
      });
      this.dirty.set(false);
      this.toast.success('Agent saved.');
      const updated = await this.svc.getById(a.id);
      this.agent.set(updated);
    } catch {
      this.toast.error('Could not save agent — please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  confirmToggleStatus(): void {
    this.showConfirmStatus.set(true);
  }

  cancelToggleStatus(): void {
    this.showConfirmStatus.set(false);
  }

  async doToggleStatus(): Promise<void> {
    const a = this.agent();
    if (!a) return;
    const next: CallAgentStatus = a.status === 'Active' ? 'Paused' : 'Active';
    this.showConfirmStatus.set(false);
    try {
      await this.svc.setStatus(a.id, next);
      this.agent.set({ ...a, status: next });
      this.toast.success(next === 'Active' ? 'Agent activated.' : 'Agent paused.');
    } catch {
      this.toast.error('Could not update status.');
    }
  }

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    try {
      const agent = await this.svc.getById(id);
      this.agent.set(agent);
      this.agentName.set(agent.name);
      this.agentDescription.set(agent.description ?? '');
      this.agentPersonaName.set(agent.agentPersonaName);
      this.agentVoice.set(agent.agentVoice);
      this.goal.set(agent.goal);
      this.greeting.set(agent.greeting);
      this.maxAttempts.set(agent.maxAttempts);
      this.retryIntervalHours.set(agent.retryIntervalHours);
      this.callWindowStart.set(agent.callWindowStart);
      this.callWindowEnd.set(agent.callWindowEnd);
    } catch {
      this.toast.error('Could not load agent.');
      this.router.navigate(['/crm/automation/ai-calls']);
    } finally {
      this.loading.set(false);
    }
  }
}
