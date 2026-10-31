import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ToastService } from '../../../core/toast/toast.service';
import {
  ActionType,
  AutomationFlow,
  AutomationService,
  AutomationStep,
  FlowStatus,
  TriggerType,
} from './automation.service';
import { ConversationService, WhatsAppTemplateDto } from '../inbox/conversation.service';

type StepDraft = Omit<AutomationStep, 'id'> & { id: string };

@Component({
  selector: 'app-whatsapp-flow-editor',
  standalone: true,
  imports: [
    FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, IconComponent, ModalComponent,
    PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './whatsapp-flow-editor.component.html',
})
export class WhatsappFlowEditorComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly svc = inject(AutomationService);
  private readonly convSvc = inject(ConversationService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);
  flow = signal<AutomationFlow | null>(null);
  templates = signal<WhatsAppTemplateDto[]>([]);

  // Editable state (mirrors flow, edited locally until Save)
  flowName = signal('');
  flowDescription = signal('');
  triggerType = signal<TriggerType>('NewConversation');
  triggerKeyword = signal('');
  triggerNoReplyHours = signal(1);
  stopOnReply = signal(true);
  steps = signal<StepDraft[]>([]);
  dirty = signal(false);

  showAddStepModal = signal(false);
  addStepError = signal('');
  newStep: StepDraft = this.emptyStep();

  showConfirmDelete = signal(false);
  pendingDeleteStepId = signal<string | null>(null);
  showConfirmStatus = signal(false);
  draggedIndex = signal<number | null>(null);
  dragOverIndex = signal<number | null>(null);

  readonly breadcrumbs = computed(() => [
    { label: 'CRM', routerLink: '/crm/dashboard' },
    { label: 'WhatsApp Automation', routerLink: '/crm/automation/whatsapp' },
    { label: this.flowName() || 'Flow Editor' },
  ]);

  readonly triggerOptions: { value: TriggerType; label: string }[] = [
    { value: 'NewConversation', label: 'New conversation opened' },
    { value: 'KeywordReceived', label: 'Keyword received in message' },
    { value: 'StageChanged', label: 'Lead stage changed' },
    { value: 'NoReply', label: 'No reply after N hours' },
    { value: 'BusinessHoursStart', label: 'Business hours start' },
    { value: 'BusinessHoursEnd', label: 'Business hours end (after-hours)' },
    { value: 'LeadAssigned', label: 'Lead assigned to agent' },
    { value: 'Manual', label: 'Manual trigger only' },
  ];

  readonly actionOptions: { value: ActionType; label: string; icon: IconName }[] = [
    { value: 'SendTemplate', label: 'Send WhatsApp Template', icon: 'file-text' },
    { value: 'SendMessage', label: 'Send Free-form Message', icon: 'mail' },
    { value: 'Wait', label: 'Wait (delay)', icon: 'clock' },
    { value: 'AssignAgent', label: 'Assign to Agent', icon: 'user-circle' },
    { value: 'MoveStage', label: 'Move Lead to Stage', icon: 'arrow-right' },
    { value: 'AddLabel', label: 'Add Label to Conversation', icon: 'tag' },
    { value: 'CreateTask', label: 'Create Follow-up Task', icon: 'clipboard-list' },
  ];

  statusTone(status: FlowStatus): BadgeTone {
    if (status === 'Active') return 'success';
    if (status === 'Paused') return 'warning';
    return 'neutral';
  }

  stepIcon(action: ActionType): IconName {
    return this.actionOptions.find((a) => a.value === action)?.icon ?? 'activity';
  }

  stepLabel(action: ActionType): string {
    return this.actionOptions.find((a) => a.value === action)?.label ?? action;
  }

  stepSummary(step: StepDraft): string {
    switch (step.actionType) {
      case 'SendTemplate': return step.templateName ? `Template: ${step.templateName}` : 'No template selected';
      case 'SendMessage': return step.messageBody ? step.messageBody.slice(0, 60) + (step.messageBody.length > 60 ? '…' : '') : 'No message body';
      case 'Wait': return step.waitMinutes ? `Wait ${step.waitMinutes >= 60 ? Math.round(step.waitMinutes / 60) + 'h' : step.waitMinutes + 'm'}` : 'Wait 0m';
      case 'AssignAgent': return step.agentName ? `Assign to ${step.agentName}` : 'Round-robin assignment';
      case 'MoveStage': return step.stageName ? `Move to "${step.stageName}"` : 'No stage set';
      case 'AddLabel': return step.labelName ? `Label: ${step.labelName}` : 'No label set';
      case 'CreateTask': return step.taskTitle ? `Task: ${step.taskTitle}` : 'No task title';
      default: return '';
    }
  }

  emptyStep(): StepDraft {
    return {
      id: crypto.randomUUID(),
      order: 0,
      actionType: 'SendTemplate',
      templateId: '',
      templateName: '',
      messageBody: '',
      waitMinutes: 60,
      agentId: '',
      agentName: '',
      stageId: '',
      stageName: '',
      labelId: '',
      labelName: '',
      taskTitle: '',
    };
  }

  openAddStep(): void {
    this.newStep = this.emptyStep();
    this.addStepError.set('');
    this.showAddStepModal.set(true);
  }

  onNewStepActionChange(action: ActionType): void {
    this.newStep = { ...this.emptyStep(), actionType: action };
  }

  onTemplateSelect(templateId: string): void {
    const tmpl = this.templates().find((t) => t.id === templateId);
    this.newStep.templateId = templateId;
    this.newStep.templateName = tmpl?.name ?? '';
  }

  addStep(): void {
    if (this.newStep.actionType === 'SendTemplate' && !this.newStep.templateId) {
      this.addStepError.set('Please select a template.');
      return;
    }
    if (this.newStep.actionType === 'SendMessage' && !this.newStep.messageBody?.trim()) {
      this.addStepError.set('Message body is required.');
      return;
    }
    const order = this.steps().length + 1;
    this.steps.update((s) => [...s, { ...this.newStep, id: crypto.randomUUID(), order }]);
    this.dirty.set(true);
    this.showAddStepModal.set(false);
  }

  confirmDeleteStep(id: string): void {
    this.pendingDeleteStepId.set(id);
    this.showConfirmDelete.set(true);
  }

  cancelDeleteStep(): void {
    this.pendingDeleteStepId.set(null);
    this.showConfirmDelete.set(false);
  }

  removeStep(id: string): void {
    this.steps.update((s) =>
      s.filter((step) => step.id !== id).map((step, i) => ({ ...step, order: i + 1 })),
    );
    this.dirty.set(true);
    this.pendingDeleteStepId.set(null);
    this.showConfirmDelete.set(false);
  }

  moveStep(id: string, dir: 'up' | 'down'): void {
    const list = [...this.steps()];
    const idx = list.findIndex((s) => s.id === id);
    const swapIdx = dir === 'up' ? idx - 1 : idx + 1;
    if (swapIdx < 0 || swapIdx >= list.length) return;
    [list[idx], list[swapIdx]] = [list[swapIdx], list[idx]];
    this.steps.set(list.map((s, i) => ({ ...s, order: i + 1 })));
    this.dirty.set(true);
  }

  markDirty(): void {
    this.dirty.set(true);
  }

  onDragStart(idx: number): void {
    this.draggedIndex.set(idx);
  }

  onDragOver(event: DragEvent, idx: number): void {
    event.preventDefault();
    this.dragOverIndex.set(idx);
  }

  onDrop(idx: number): void {
    const from = this.draggedIndex();
    if (from === null || from === idx) {
      this.draggedIndex.set(null);
      this.dragOverIndex.set(null);
      return;
    }
    const list = [...this.steps()];
    const [moved] = list.splice(from, 1);
    list.splice(idx, 0, moved);
    this.steps.set(list.map((s, i) => ({ ...s, order: i + 1 })));
    this.dirty.set(true);
    this.draggedIndex.set(null);
    this.dragOverIndex.set(null);
  }

  onDragEnd(): void {
    this.draggedIndex.set(null);
    this.dragOverIndex.set(null);
  }

  async save(): Promise<void> {
    if (!this.flowName().trim()) { this.toast.error('Flow name is required.'); return; }
    const f = this.flow();
    if (!f) return;
    this.saving.set(true);
    try {
      await this.svc.update(f.id, {
        name: this.flowName(),
        description: this.flowDescription() || null,
        trigger: {
          type: this.triggerType(),
          keyword: this.triggerType() === 'KeywordReceived' ? this.triggerKeyword() : undefined,
          noReplyHours: this.triggerType() === 'NoReply' ? this.triggerNoReplyHours() : undefined,
        },
        steps: this.steps().map((s, i) => ({ ...s, order: i + 1 })),
        stopOnReply: this.stopOnReply(),
      });
      this.dirty.set(false);
      this.toast.success('Flow saved.');
      const updated = await this.svc.getById(f.id);
      this.flow.set(updated);
    } catch {
      this.toast.error('Could not save flow — please try again.');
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
    const f = this.flow();
    if (!f) return;
    const next: FlowStatus = f.status === 'Active' ? 'Paused' : 'Active';
    this.showConfirmStatus.set(false);
    try {
      await this.svc.setStatus(f.id, next);
      this.flow.set({ ...f, status: next });
      this.toast.success(next === 'Active' ? 'Flow activated.' : 'Flow paused.');
    } catch {
      this.toast.error('Could not update status.');
    }
  }

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    try {
      const [flow, templates] = await Promise.all([
        this.svc.getById(id),
        this.convSvc.getWhatsAppTemplates().catch(() => [] as WhatsAppTemplateDto[]),
      ]);
      this.flow.set(flow);
      this.templates.set(templates);
      this.flowName.set(flow.name);
      this.flowDescription.set(flow.description ?? '');
      this.triggerType.set(flow.trigger.type);
      this.triggerKeyword.set(flow.trigger.keyword ?? '');
      this.triggerNoReplyHours.set(flow.trigger.noReplyHours ?? 1);
      this.stopOnReply.set(flow.stopOnReply);
      this.steps.set(
        flow.steps
          .slice()
          .sort((a, b) => a.order - b.order)
          .map((s) => ({ ...s })),
      );
    } catch {
      this.toast.error('Could not load flow.');
      this.router.navigate(['/crm/automation/whatsapp']);
    } finally {
      this.loading.set(false);
    }
  }
}
