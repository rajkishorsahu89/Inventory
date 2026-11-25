import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MarketingService, BroadcastAutomation, CreateAutomationRequest, WaTemplate } from './marketing.service';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';

type TriggerEvent = 'LeadCreated' | 'OpportunityWon' | 'OpportunityLost' | 'ContactCreated';
type AutomationChannel = 'WhatsApp' | 'FacebookMessenger' | 'Instagram' | 'AICallAgent';

const TRIGGER_LABELS: Record<TriggerEvent, string> = {
  LeadCreated: 'Lead Created',
  OpportunityWon: 'Opportunity Won',
  OpportunityLost: 'Opportunity Lost',
  ContactCreated: 'Contact Created',
};

interface ChannelMeta { label: string; icon: IconName; color: string; tone: BadgeTone; usesTemplate: boolean; }

const CHANNEL_META: Record<AutomationChannel, ChannelMeta> = {
  WhatsApp:         { label: 'WhatsApp',          icon: 'chat-bubble-left-right', color: 'bg-green-500',  tone: 'success',  usesTemplate: true },
  FacebookMessenger:{ label: 'Facebook Messenger', icon: 'users',                  color: 'bg-indigo-600', tone: 'primary',  usesTemplate: true },
  Instagram:        { label: 'Instagram',          icon: 'photo',                  color: 'bg-pink-500',   tone: 'warning',  usesTemplate: true },
  AICallAgent:      { label: 'AI Call Agent',      icon: 'phone',                  color: 'bg-violet-600', tone: 'neutral',  usesTemplate: false },
};

const CHANNEL_OPTIONS: { value: AutomationChannel; label: string }[] = [
  { value: 'WhatsApp',          label: 'WhatsApp' },
  { value: 'FacebookMessenger', label: 'Facebook Messenger' },
  { value: 'Instagram',         label: 'Instagram' },
  { value: 'AICallAgent',       label: 'AI Call Agent' },
];

@Component({
  selector: 'app-marketing-automations',
  standalone: true,
  imports: [DatePipe, FormsModule, BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Triggered Automations" subtitle="Automatically engage contacts via WhatsApp, Messenger, Instagram or AI calling when CRM events occur.">
        <app-button (click)="openCreate()">
          <app-icon name="plus" [size]="3.5" /> New Automation
        </app-button>
      </app-page-header>

      <!-- Channel filter -->
      <div class="flex items-center gap-1 rounded-[5px] border border-border bg-surface p-1 w-fit">
        <button (click)="filterChannel.set(null)"
                class="rounded px-3 py-1 text-[12px] font-medium transition-colors"
                [class.bg-primary]="!filterChannel()"
                [class.text-white]="!filterChannel()"
                [class.text-fg-muted]="!!filterChannel()"
                [class.hover:bg-surface-hover]="!!filterChannel()">
          All
        </button>
        @for (ch of channelOptions; track ch.value) {
          <button (click)="filterChannel.set(ch.value)"
                  class="flex items-center gap-1.5 rounded px-3 py-1 text-[12px] font-medium transition-colors"
                  [class.bg-primary]="filterChannel() === ch.value"
                  [class.text-white]="filterChannel() === ch.value"
                  [class.text-fg-muted]="filterChannel() !== ch.value"
                  [class.hover:bg-surface-hover]="filterChannel() !== ch.value">
            <span class="inline-block h-2 w-2 rounded-full" [class]="channelMeta(ch.value).color"></span>
            {{ ch.label }}
          </button>
        }
      </div>

      @if (loading()) {
        <app-skeleton height="300px" />
      } @else if (filtered().length === 0) {
        <app-empty-state
          icon="activity"
          title="No automations yet"
          description="Create your first triggered automation to automatically engage contacts across channels.">
          <app-button (click)="openCreate()">
            <app-icon name="plus" [size]="3.5" /> New Automation
          </app-button>
        </app-empty-state>
      } @else {
        <div class="overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-xs)]">
          <table class="w-full text-[13px]">
            <thead class="border-b border-border bg-surface-hover">
              <tr>
                <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Name</th>
                <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Channel</th>
                <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Trigger</th>
                <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Action</th>
                <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Fired</th>
                <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Status</th>
                <th class="px-4 py-3"></th>
              </tr>
            </thead>
            <tbody class="divide-y divide-border">
              @for (a of filtered(); track a.id) {
                <tr class="transition-colors hover:bg-surface-hover">
                  <td class="px-4 py-3 font-medium text-fg">{{ a.name }}</td>
                  <td class="px-4 py-3">
                    <div class="flex items-center gap-2">
                      <span class="flex h-6 w-6 flex-shrink-0 items-center justify-center rounded-full text-white"
                            [class]="channelMeta(asChannel(a.channel)).color">
                        <app-icon [name]="channelMeta(asChannel(a.channel)).icon" [size]="3.5" />
                      </span>
                      <span class="text-fg-muted">{{ channelMeta(asChannel(a.channel)).label }}</span>
                    </div>
                  </td>
                  <td class="px-4 py-3 text-fg-muted">{{ triggerLabel(a.triggerEvent) }}</td>
                  <td class="px-4 py-3 text-fg-muted">
                    @if (a.channel === 'AICallAgent') {
                      <span class="font-medium text-violet-600 dark:text-violet-400">AI Call</span>
                    } @else {
                      {{ a.templateName || '—' }}
                    }
                  </td>
                  <td class="px-4 py-3 text-fg-muted">
                    {{ a.totalFired }}
                    @if (a.lastFiredAt) {
                      <span class="ml-1 text-[11px] text-fg-muted">(last {{ a.lastFiredAt | date:'mediumDate' }})</span>
                    }
                  </td>
                  <td class="px-4 py-3">
                    <app-badge [tone]="a.isActive ? 'success' : 'neutral'">{{ a.isActive ? 'Active' : 'Paused' }}</app-badge>
                  </td>
                  <td class="px-4 py-3">
                    <div class="flex items-center justify-end gap-1">
                      <button class="rounded p-1.5 text-fg-muted transition-colors hover:bg-surface-hover hover:text-primary"
                              (click)="toggleActive(a)" [title]="a.isActive ? 'Pause' : 'Activate'">
                        <app-icon [name]="a.isActive ? 'pause-circle' : 'play-circle'" [size]="4" />
                      </button>
                      <button class="rounded p-1.5 text-fg-muted transition-colors hover:bg-surface-hover hover:text-fg" (click)="openEdit(a)">
                        <app-icon name="pencil" [size]="4" />
                      </button>
                      <button class="rounded p-1.5 text-fg-muted transition-colors hover:bg-red-50 hover:text-red-600 dark:hover:bg-red-900/20" (click)="confirmDelete(a)">
                        <app-icon name="trash" [size]="4" />
                      </button>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <!-- Create / Edit Modal -->
      @if (showModal()) {
        <app-modal [title]="editingId() ? 'Edit Automation' : 'New Automation'" (close)="closeModal()">
          <div class="max-h-[75vh] space-y-4 overflow-y-auto">
            @if (!editingId()) {
              <div>
                <label class="mb-2 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Channel</label>
                <div class="grid grid-cols-2 gap-2">
                  @for (ch of channelOptions; track ch.value) {
                    <button type="button"
                            (click)="form.channel = ch.value; form.templateId = ''; form.templateName = ''; form.agentScript = null"
                            class="flex items-center gap-2.5 rounded-[5px] border-2 px-3 py-2.5 text-left text-[13px] font-medium transition-all"
                            [class.border-primary]="form.channel === ch.value"
                            [class.bg-primary/5]="form.channel === ch.value"
                            [class.text-primary]="form.channel === ch.value"
                            [class.border-border]="form.channel !== ch.value"
                            [class.text-fg]="form.channel !== ch.value"
                            [class.hover:border-primary/40]="form.channel !== ch.value">
                      <span class="flex h-7 w-7 flex-shrink-0 items-center justify-center rounded-full text-white"
                            [class]="channelMeta(ch.value).color">
                        <app-icon [name]="channelMeta(ch.value).icon" [size]="3.5" />
                      </span>
                      {{ ch.label }}
                    </button>
                  }
                </div>
              </div>
            }

            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Automation Name</label>
              <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                     [(ngModel)]="form.name" placeholder="e.g. Welcome new lead via WhatsApp" />
            </div>

            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Trigger Event</label>
              <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                      [(ngModel)]="form.triggerEvent">
                <option value="">Select trigger…</option>
                @for (opt of triggerOptions; track opt.value) {
                  <option [value]="opt.value">{{ opt.label }}</option>
                }
              </select>
            </div>

            @if (form.channel !== 'AICallAgent') {
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Message Template</label>
                <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                        [(ngModel)]="form.templateId" (change)="onTemplateChange()">
                  <option value="">Select template…</option>
                  @for (t of templates(); track t.id) {
                    <option [value]="t.id">{{ t.name }} ({{ t.language }})</option>
                  }
                </select>
              </div>
              @if (selectedTemplateBody()) {
                <div class="whitespace-pre-line rounded-[5px] border border-border bg-surface-hover p-3 text-[12px] text-fg-muted">
                  {{ selectedTemplateBody() }}
                </div>
              }
            }

            @if (form.channel === 'AICallAgent') {
              <div class="flex gap-2 rounded-[5px] border border-violet-200 bg-violet-50 p-3 text-[12px] text-violet-700 dark:border-violet-800 dark:bg-violet-900/20 dark:text-violet-400">
                <app-icon name="phone" [size]="4" class="mt-0.5 flex-shrink-0" />
                <span>When the trigger fires, the AI call agent will automatically dial the contact and follow the script below.</span>
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Agent Script / Instructions</label>
                <textarea class="w-full resize-none rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                          rows="5"
                          [(ngModel)]="form.agentScript"
                          placeholder="Hi, I'm calling from [Company]. You recently expressed interest in our product…"></textarea>
                <p class="mt-1 text-[11px] text-fg-muted">The AI agent will use this script as the conversation guide during the call.</p>
              </div>
            }

            <div class="flex justify-end gap-2 border-t border-border pt-3">
              <app-button variant="secondary" (click)="closeModal()">Cancel</app-button>
              <app-button [disabled]="!canSave()" (click)="save()">
                {{ editingId() ? 'Save Changes' : 'Create Automation' }}
              </app-button>
            </div>
          </div>
        </app-modal>
      }

      <!-- Delete Confirm Modal -->
      @if (deletingId()) {
        <app-modal title="Delete Automation" (close)="deletingId.set(null)">
          <p class="text-[13px] text-fg-muted">Are you sure you want to delete <strong class="text-fg">{{ deletingName() }}</strong>? This cannot be undone.</p>
          <div class="mt-4 flex justify-end gap-2">
            <app-button variant="secondary" (click)="deletingId.set(null)">Cancel</app-button>
            <app-button variant="danger" (click)="doDelete()">Delete</app-button>
          </div>
        </app-modal>
      }
    </div>
  `,
})
export class MarketingAutomationsComponent implements OnInit {
  private readonly svc = inject(MarketingService);

  automations = signal<BroadcastAutomation[]>([]);
  templates = signal<WaTemplate[]>([]);
  loading = signal(true);
  filterChannel = signal<AutomationChannel | null>(null);

  showModal = signal(false);
  editingId = signal<string | null>(null);
  deletingId = signal<string | null>(null);
  deletingName = signal('');

  form: CreateAutomationRequest & { templateId: string } = {
    name: '',
    channel: 'WhatsApp',
    triggerEvent: '',
    templateId: '',
    templateName: '',
    agentScript: null,
  };

  readonly channelOptions = CHANNEL_OPTIONS;

  readonly triggerOptions: { value: TriggerEvent; label: string }[] = [
    { value: 'LeadCreated', label: 'Lead Created' },
    { value: 'OpportunityWon', label: 'Opportunity Won' },
    { value: 'OpportunityLost', label: 'Opportunity Lost' },
    { value: 'ContactCreated', label: 'Contact Created' },
  ];

  filtered = computed(() => {
    const ch = this.filterChannel();
    return ch ? this.automations().filter((a) => a.channel === ch) : this.automations();
  });

  selectedTemplateBody = computed(() => {
    const t = this.templates().find((t) => t.id === this.form.templateId);
    return t?.bodyText ?? '';
  });

  async ngOnInit() {
    const [automations, templates] = await Promise.all([
      this.svc.getAutomations(),
      this.svc.getTemplates('WhatsApp'),
    ]);
    this.automations.set(automations);
    this.templates.set(templates);
    this.loading.set(false);
  }

  channelMeta(ch: AutomationChannel): ChannelMeta {
    return CHANNEL_META[ch] ?? CHANNEL_META['WhatsApp'];
  }

  asChannel(ch: string): AutomationChannel {
    return (ch as AutomationChannel) in CHANNEL_META ? (ch as AutomationChannel) : 'WhatsApp';
  }

  triggerLabel(event: string): string {
    return TRIGGER_LABELS[event as TriggerEvent] ?? event;
  }

  openCreate() {
    this.editingId.set(null);
    this.form = { name: '', channel: 'WhatsApp', triggerEvent: '', templateId: '', templateName: '', agentScript: null };
    this.showModal.set(true);
  }

  openEdit(a: BroadcastAutomation) {
    this.editingId.set(a.id);
    this.form = {
      name: a.name,
      channel: a.channel || 'WhatsApp',
      triggerEvent: a.triggerEvent,
      templateId: a.templateId,
      templateName: a.templateName,
      agentScript: a.agentScript ?? null,
    };
    this.showModal.set(true);
  }

  closeModal() {
    this.showModal.set(false);
    this.editingId.set(null);
  }

  onTemplateChange() {
    const t = this.templates().find((t) => t.id === this.form.templateId);
    this.form.templateName = t?.name ?? '';
  }

  canSave(): boolean {
    if (!this.form.name.trim() || !this.form.triggerEvent || !this.form.channel) return false;
    if (this.form.channel === 'AICallAgent') return !!(this.form.agentScript?.trim());
    return !!this.form.templateId;
  }

  async save() {
    if (!this.canSave()) return;
    const req: CreateAutomationRequest = {
      name: this.form.name.trim(),
      channel: this.form.channel,
      triggerEvent: this.form.triggerEvent,
      templateId: this.form.templateId,
      templateName: this.form.templateName,
      agentScript: this.form.agentScript || null,
    };
    const id = this.editingId();
    if (id) {
      await this.svc.updateAutomation(id, req);
    } else {
      await this.svc.createAutomation(req);
    }
    this.closeModal();
    this.automations.set(await this.svc.getAutomations());
  }

  async toggleActive(a: BroadcastAutomation) {
    await this.svc.setAutomationActive(a.id, !a.isActive);
    this.automations.set(await this.svc.getAutomations());
  }

  confirmDelete(a: BroadcastAutomation) {
    this.deletingId.set(a.id);
    this.deletingName.set(a.name);
  }

  async doDelete() {
    const id = this.deletingId();
    if (!id) return;
    await this.svc.deleteAutomation(id);
    this.deletingId.set(null);
    this.automations.set(await this.svc.getAutomations());
  }
}
