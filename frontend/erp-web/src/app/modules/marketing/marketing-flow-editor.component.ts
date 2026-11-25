import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ToastService } from '../../core/toast/toast.service';
import {
  ActionType,
  AutomationChannel,
  AutomationFlow,
  AutomationService,
  AutomationStep,
  FlowStatus,
  InteractiveListSection,
  TriggerType,
} from '../crm/automation/automation.service';
import { MarketingService, WaTemplate } from './marketing.service';

type StepDraft = Omit<AutomationStep, 'id'> & { id: string; listSections?: InteractiveListSection[] };

const CHANNEL_SLUGS: Record<string, AutomationChannel> = {
  whatsapp: 'WhatsApp',
  facebook: 'FacebookMessenger',
  instagram: 'Instagram',
};

const CHANNEL_LABELS: Record<string, string> = {
  WhatsApp: 'WhatsApp',
  FacebookMessenger: 'Facebook Messenger',
  Instagram: 'Instagram',
};

const CHANNEL_LIST_ROUTES: Record<string, string> = {
  WhatsApp: '/marketing/automations/whatsapp',
  FacebookMessenger: '/marketing/automations/facebook',
  Instagram: '/marketing/automations/instagram',
};

@Component({
  selector: 'app-marketing-flow-editor',
  standalone: true,
  imports: [
    FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, IconComponent, ModalComponent,
    PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './marketing-flow-editor.component.html',
})
export class MarketingFlowEditorComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly svc = inject(AutomationService);
  private readonly mktSvc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  channel!: AutomationChannel;
  channelSlug!: string;

  loading = signal(true);
  saving = signal(false);
  flow = signal<AutomationFlow | null>(null);
  templates = signal<WaTemplate[]>([]);

  flowName = signal('');
  flowDescription = signal('');
  triggerType = signal<TriggerType>('NewConversation');
  triggerKeyword = signal('');
  triggerButtonPayload = signal('');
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
  showEditStepModal = signal(false);
  editingStep: StepDraft = this.emptyStep();
  editStepError = signal('');
  draggedIndex = signal<number | null>(null);
  dragOverIndex = signal<number | null>(null);

  readonly breadcrumbs = computed(() => {
    const channelLabel = CHANNEL_LABELS[this.channel] ?? 'Automation';
    return [
      { label: 'Marketing', routerLink: '/marketing/campaigns' },
      { label: channelLabel + ' Automation', routerLink: CHANNEL_LIST_ROUTES[this.channel] },
      { label: this.flowName() || 'Flow Editor' },
    ];
  });

  readonly triggerOptions: { value: TriggerType; label: string }[] = [
    { value: 'NewConversation', label: 'New conversation opened' },
    { value: 'KeywordReceived', label: 'Keyword received in message' },
    { value: 'ButtonReplied', label: 'Button tapped (Quick Reply)' },
    { value: 'ListReplied', label: 'Option selected from list' },
    { value: 'StageChanged', label: 'Lead stage changed' },
    { value: 'NoReply', label: 'No reply after N hours' },
    { value: 'BusinessHoursStart', label: 'Business hours start' },
    { value: 'BusinessHoursEnd', label: 'Business hours end (after-hours)' },
    { value: 'LeadAssigned', label: 'Lead assigned to agent' },
    { value: 'CommentOnPost', label: 'Comment on post' },
    { value: 'StoryMention', label: 'Story mention' },
    { value: 'Manual', label: 'Manual trigger only' },
  ];

  get actionOptions(): { value: ActionType; label: string; icon: IconName }[] {
    const templateLabel =
      this.channel === 'WhatsApp'          ? 'Send WhatsApp Template' :
      this.channel === 'FacebookMessenger' ? 'Send Messenger Template' :
                                             'Send Instagram Template';
    const base: { value: ActionType; label: string; icon: IconName }[] = [
      { value: 'SendTemplate',        label: templateLabel,                      icon: 'file-text' },
      { value: 'SendMessage',         label: 'Send Free-form Message',           icon: 'mail' },
      { value: 'SendInteractiveList', label: 'Send Option List (picker)',        icon: 'list' },
      { value: 'Wait',                label: 'Wait (delay)',                     icon: 'clock' },
      { value: 'AssignAgent',         label: 'Assign to Agent',                  icon: 'user-circle' },
      { value: 'MoveStage',           label: 'Move Lead to Stage',               icon: 'arrow-right' },
      { value: 'AddLabel',            label: 'Add Label',                        icon: 'tag' },
      { value: 'CreateTask',          label: 'Create Follow-up Task',            icon: 'clipboard-list' },
    ];
    // Interactive list picker is WhatsApp-only (Meta's list picker API)
    if (this.channel !== 'WhatsApp') return base.filter((a) => a.value !== 'SendInteractiveList');
    return base;
  }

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
      case 'SendInteractiveList': {
        const rows = step.listSections?.flatMap(s => s.rows).length ?? 0;
        return `${rows} option${rows !== 1 ? 's' : ''} · button: "${step.listButtonText || 'button'}"`;
      }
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
      actionType: 'SendMessage',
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
      listButtonText: '',
      listSections: [{ title: 'Options', rows: [{ id: '', title: '', description: '' }] }],
    };
  }

  addListRow(step: StepDraft): void {
    step.listSections ??= [{ title: 'Options', rows: [] }];
    step.listSections[0].rows.push({ id: '', title: '', description: '' });
  }

  removeListRow(step: StepDraft, idx: number): void {
    step.listSections?.[0]?.rows.splice(idx, 1);
  }

  private sectionsToJson(step: StepDraft): string {
    const sections = step.listSections ?? [];
    return JSON.stringify(sections.map(s => ({
      title: s.title,
      rows: s.rows.map(r => ({ id: r.id || r.title.toLowerCase().replace(/\s+/g, '_'), title: r.title, description: r.description }))
    })));
  }

  private jsonToSections(json?: string): InteractiveListSection[] {
    if (!json) return [{ title: 'Options', rows: [{ id: '', title: '', description: '' }] }];
    try { return JSON.parse(json); } catch { return [{ title: 'Options', rows: [] }]; }
  }

  openAddStep(): void {
    this.newStep = this.emptyStep();
    this.newStep.actionType = 'SendTemplate';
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
      this.addStepError.set('Please select a template.'); return;
    }
    if (this.newStep.actionType === 'SendMessage' && !this.newStep.messageBody?.trim()) {
      this.addStepError.set('Message body is required.'); return;
    }
    if (this.newStep.actionType === 'SendInteractiveList') {
      if (!this.newStep.messageBody?.trim()) { this.addStepError.set('Message body is required.'); return; }
      if (!this.newStep.listButtonText?.trim()) { this.addStepError.set('Button text is required.'); return; }
      this.newStep.listSectionsJson = this.sectionsToJson(this.newStep);
    }
    const order = this.steps().length + 1;
    this.steps.update((s) => [...s, { ...this.newStep, id: crypto.randomUUID(), order }]);
    this.dirty.set(true);
    this.showAddStepModal.set(false);
  }

  openEditStep(step: StepDraft): void {
    this.editingStep = { ...step, listSections: this.jsonToSections(step.listSectionsJson) };
    this.editStepError.set('');
    this.showEditStepModal.set(true);
  }

  onEditStepActionChange(action: ActionType): void {
    this.editingStep = { ...this.emptyStep(), id: this.editingStep.id, order: this.editingStep.order, actionType: action };
  }

  onEditTemplateSelect(templateId: string): void {
    const tmpl = this.templates().find(t => t.id === templateId);
    this.editingStep.templateId = templateId;
    this.editingStep.templateName = tmpl?.name ?? '';
  }

  saveEditStep(): void {
    if (this.editingStep.actionType === 'SendTemplate' && !this.editingStep.templateId) {
      this.editStepError.set('Please select a template.'); return;
    }
    if (this.editingStep.actionType === 'SendMessage' && !this.editingStep.messageBody?.trim()) {
      this.editStepError.set('Message body is required.'); return;
    }
    if (this.editingStep.actionType === 'SendInteractiveList') {
      if (!this.editingStep.messageBody?.trim()) { this.editStepError.set('Message body is required.'); return; }
      if (!this.editingStep.listButtonText?.trim()) { this.editStepError.set('Button text is required.'); return; }
      this.editingStep.listSectionsJson = this.sectionsToJson(this.editingStep);
    }
    this.steps.update(s => s.map(x => x.id === this.editingStep.id ? { ...this.editingStep } : x));
    this.dirty.set(true);
    this.showEditStepModal.set(false);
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

  markDirty(): void { this.dirty.set(true); }

  onDragStart(idx: number): void { this.draggedIndex.set(idx); }
  onDragOver(event: DragEvent, idx: number): void { event.preventDefault(); this.dragOverIndex.set(idx); }
  onDragEnd(): void { this.draggedIndex.set(null); this.dragOverIndex.set(null); }

  onDrop(idx: number): void {
    const from = this.draggedIndex();
    if (from === null || from === idx) { this.draggedIndex.set(null); this.dragOverIndex.set(null); return; }
    const list = [...this.steps()];
    const [moved] = list.splice(from, 1);
    list.splice(idx, 0, moved);
    this.steps.set(list.map((s, i) => ({ ...s, order: i + 1 })));
    this.dirty.set(true);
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
          buttonPayload: (this.triggerType() === 'ButtonReplied' || this.triggerType() === 'ListReplied') ? this.triggerButtonPayload() : undefined,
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

  confirmToggleStatus(): void { this.showConfirmStatus.set(true); }
  cancelToggleStatus(): void { this.showConfirmStatus.set(false); }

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
    this.channelSlug = this.route.snapshot.data['channelSlug'] as string;
    this.channel = CHANNEL_SLUGS[this.channelSlug] ?? 'WhatsApp';
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    try {
      const [flow, templates] = await Promise.all([
        this.svc.getById(id),
        this.mktSvc.getTemplates(this.channel).catch(() => [] as WaTemplate[]),
      ]);
      this.flow.set(flow);
      this.templates.set(templates);
      this.flowName.set(flow.name);
      this.flowDescription.set(flow.description ?? '');
      this.triggerType.set(flow.trigger.type);
      this.triggerKeyword.set(flow.trigger.keyword ?? '');
      this.triggerButtonPayload.set(flow.trigger.buttonPayload ?? '');
      this.triggerNoReplyHours.set(flow.trigger.noReplyHours ?? 1);
      this.stopOnReply.set(flow.stopOnReply);
      this.steps.set(
        flow.steps.slice().sort((a, b) => a.order - b.order)
          .map((s) => ({ ...s, listSections: this.jsonToSections(s.listSectionsJson) })),
      );
    } catch {
      this.toast.error('Could not load flow.');
      this.router.navigate([CHANNEL_LIST_ROUTES[this.channel] ?? '/marketing/campaigns']);
    } finally {
      this.loading.set(false);
    }
  }
}
