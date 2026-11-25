import { Component, EventEmitter, OnInit, Output, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { Contact, ContactService } from '../crm/contacts/contact.service';
import { ConversationService, WhatsAppTemplateDto } from '../crm/inbox/conversation.service';
import { BroadcastService } from '../crm/broadcast/broadcast.service';
import { AudienceSegment, AudienceSegmentMember, MarketingService } from './marketing.service';

type Step = 1 | 2 | 3;
type RecipientMode = 'contacts' | 'segment';

@Component({
  selector: 'app-marketing-create-campaign-modal',
  standalone: true,
  imports: [FormsModule, BadgeComponent, ButtonComponent, IconComponent, ModalComponent, SkeletonComponent],
  template: `
    <app-modal [title]="stepTitle()" (close)="closed.emit()">
      <!-- Step indicator -->
      <div class="mb-5 flex items-center gap-2 text-[12px] text-fg-muted">
        @for (s of [1,2,3]; track s) {
          <div class="flex items-center gap-1.5">
            <div class="flex h-5 w-5 items-center justify-center rounded-full text-[11px] font-semibold transition-colors"
              [class.bg-primary]="step() === s"
              [class.text-white]="step() === s"
              [class.bg-primary/20]="step() !== s && completedStep() >= s"
              [class.text-primary]="step() !== s && completedStep() >= s"
              [class.bg-surface-hover]="completedStep() < s && step() !== s"
              [class.text-fg-muted]="completedStep() < s && step() !== s">
              {{ s }}
            </div>
            <span [class.text-fg]="step() === s" [class.font-medium]="step() === s">
              {{ s === 1 ? 'Template' : s === 2 ? 'Recipients' : 'Review' }}
            </span>
          </div>
          @if (s < 3) {
            <div class="h-px flex-1 bg-border"></div>
          }
        }
      </div>

      <!-- Step 1: Name + template -->
      @if (step() === 1) {
        <div class="space-y-4">
          <div>
            <label class="block text-[12px] font-medium text-fg-muted mb-1">Campaign Name</label>
            <input [ngModel]="name()" (ngModelChange)="name.set($event)"
              placeholder="e.g. November Promo Blast"
              class="w-full rounded-[5px] border border-border bg-surface px-3 py-2 text-[13px] text-fg placeholder:text-fg-muted focus:border-primary focus:outline-none" />
          </div>
          <div>
            <label class="block text-[12px] font-medium text-fg-muted mb-1">WhatsApp Template</label>
            @if (loadingTemplates()) {
              <app-skeleton [rows]="2" />
            } @else if (activeTemplates().length === 0) {
              <div class="rounded-[5px] border border-amber-200 bg-amber-50 dark:border-amber-800 dark:bg-amber-900/20 p-4 text-[12px] text-amber-700 dark:text-amber-400">
                <p class="font-medium mb-1">No approved templates available</p>
                <p>Sync templates from Meta under <strong>WA Templates</strong>, then return here.</p>
              </div>
            } @else {
              <div class="max-h-64 space-y-2 overflow-y-auto">
                @for (tmpl of activeTemplates(); track tmpl.id) {
                  <div class="cursor-pointer rounded-[5px] border p-3 text-[13px] transition-colors"
                    [class.border-primary]="selectedTemplateId() === tmpl.id"
                    [class.bg-primary/5]="selectedTemplateId() === tmpl.id"
                    [class.border-border]="selectedTemplateId() !== tmpl.id"
                    (click)="selectedTemplateId.set(tmpl.id)">
                    <div class="flex items-start justify-between gap-2">
                      <div>
                        <span class="font-medium text-fg">{{ tmpl.name }}</span>
                        <span class="ml-2 text-[11px] text-fg-muted uppercase">{{ tmpl.language }}</span>
                      </div>
                      <div class="flex items-center gap-1.5">
                        <app-badge tone="success">Approved</app-badge>
                        <app-badge tone="neutral">{{ tmpl.category }}</app-badge>
                      </div>
                    </div>
                    <p class="mt-1 line-clamp-2 text-fg-muted">{{ tmpl.bodyText }}</p>
                  </div>
                }
              </div>
            }
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <app-button variant="secondary" (click)="closed.emit()">Cancel</app-button>
            <app-button [disabled]="!canProceedStep1()" (click)="goStep(2)">
              Next: Select Recipients
              <app-icon name="chevron-right" [size]="3.5" />
            </app-button>
          </div>
        </div>
      }

      <!-- Step 2: Recipients (contacts or segment) -->
      @if (step() === 2) {
        <div class="space-y-3">
          <!-- Mode tabs -->
          <div class="flex rounded-[6px] border border-border overflow-hidden text-[12px] font-medium">
            <button class="flex-1 px-3 py-2 transition-colors"
              [class.bg-primary]="recipientMode() === 'contacts'"
              [class.text-white]="recipientMode() === 'contacts'"
              [class.text-fg-muted]="recipientMode() !== 'contacts'"
              (click)="recipientMode.set('contacts')">
              From Contacts
            </button>
            <button class="flex-1 px-3 py-2 border-l border-border transition-colors"
              [class.bg-primary]="recipientMode() === 'segment'"
              [class.text-white]="recipientMode() === 'segment'"
              [class.text-fg-muted]="recipientMode() !== 'segment'"
              (click)="recipientMode.set('segment')">
              From Segment
            </button>
          </div>

          <!-- Contacts tab -->
          @if (recipientMode() === 'contacts') {
            <div class="flex items-center gap-2">
              <input [(ngModel)]="contactSearch" placeholder="Search by name, phone, or company..."
                class="flex-1 rounded-[5px] border border-border bg-surface px-3 py-2 text-[13px] text-fg placeholder:text-fg-muted focus:border-primary focus:outline-none" />
              <app-button size="sm" variant="secondary" (click)="toggleSelectAll()">
                {{ allFilteredSelected() ? 'Deselect all' : 'Select all' }}
              </app-button>
            </div>
            @if (loadingContacts()) {
              <app-skeleton [rows]="4" />
            } @else {
              <div class="text-[12px] text-fg-muted">
                {{ selectedContactIds().size }} selected · {{ contactsWithPhone().length }} contacts with phone
              </div>
              <div class="max-h-60 overflow-y-auto space-y-1 rounded-[5px] border border-border p-1">
                @if (filteredContacts().length === 0) {
                  <p class="py-6 text-center text-[13px] text-fg-muted">No contacts match your search.</p>
                }
                @for (c of filteredContacts(); track c.id) {
                  <div class="flex cursor-pointer items-center gap-3 rounded px-3 py-2 hover:bg-surface-hover"
                    (click)="toggleContact(c.id)">
                    <input type="checkbox" [checked]="selectedContactIds().has(c.id)"
                      (click)="$event.stopPropagation()" (change)="toggleContact(c.id)"
                      class="h-4 w-4 rounded border-border accent-primary" />
                    <div class="min-w-0 flex-1">
                      <div class="text-[13px] font-medium text-fg truncate">{{ c.firstName }} {{ c.lastName }}</div>
                      <div class="text-[11px] text-fg-muted truncate">{{ c.phone }} · {{ c.companyName }}</div>
                    </div>
                  </div>
                }
              </div>
            }
          }

          <!-- Segment tab -->
          @if (recipientMode() === 'segment') {
            @if (loadingSegments()) {
              <app-skeleton [rows]="3" />
            } @else if (segments().length === 0) {
              <div class="rounded-[5px] border border-border p-6 text-center text-[13px] text-fg-muted">
                No segments yet. Create one under <strong>Segments</strong> first.
              </div>
            } @else {
              <div class="space-y-2 max-h-72 overflow-y-auto">
                @for (seg of segments(); track seg.id) {
                  <div class="cursor-pointer rounded-[5px] border p-3 text-[13px] transition-colors"
                    [class.border-primary]="selectedSegmentId() === seg.id"
                    [class.bg-primary/5]="selectedSegmentId() === seg.id"
                    [class.border-border]="selectedSegmentId() !== seg.id"
                    (click)="selectSegment(seg)">
                    <div class="flex items-center justify-between gap-2">
                      <span class="font-medium text-fg">{{ seg.name }}</span>
                      <app-badge tone="neutral">{{ seg.memberCount }} members</app-badge>
                    </div>
                    @if (seg.description) {
                      <p class="mt-0.5 text-[11px] text-fg-muted truncate">{{ seg.description }}</p>
                    }
                  </div>
                }
              </div>
              @if (selectedSegmentId() && segmentMembersLoading()) {
                <div class="text-[12px] text-fg-muted">Loading members…</div>
              } @else if (selectedSegmentId() && segmentMembers().length > 0) {
                <div class="text-[12px] text-fg-muted">
                  {{ segmentMembers().length }} members will be used as recipients.
                </div>
              }
            }
          }

          <div class="flex justify-between gap-2 pt-2">
            <app-button variant="secondary" (click)="goStep(1)">
              <app-icon name="chevron-left" [size]="3.5" />
              Back
            </app-button>
            <app-button [disabled]="!canProceedStep2()" (click)="goStep(3)">
              Next: Review
              <app-icon name="chevron-right" [size]="3.5" />
            </app-button>
          </div>
        </div>
      }

      <!-- Step 3: Review + create -->
      @if (step() === 3) {
        <div class="space-y-4">
          <div class="rounded-[5px] border border-border bg-surface-hover p-4 space-y-3 text-[13px]">
            <div class="flex justify-between">
              <span class="text-fg-muted">Campaign name</span>
              <span class="font-medium text-fg">{{ name() }}</span>
            </div>
            <div class="flex justify-between">
              <span class="text-fg-muted">Template</span>
              <span class="font-medium text-fg">{{ selectedTemplate()?.name }}</span>
            </div>
            <div class="flex justify-between">
              <span class="text-fg-muted">Channel</span>
              <span class="font-medium text-fg">WhatsApp</span>
            </div>
            <div class="flex justify-between">
              <span class="text-fg-muted">Recipients from</span>
              <span class="font-medium text-fg">
                {{ recipientMode() === 'segment' ? selectedSegmentName() + ' (segment)' : 'Contacts' }}
              </span>
            </div>
            <div class="flex justify-between">
              <span class="text-fg-muted">Recipient count</span>
              <span class="font-medium text-fg">{{ recipientCount() }}</span>
            </div>
          </div>

          <!-- Schedule -->
          <div class="rounded-[5px] border border-border p-3 space-y-2">
            <label class="flex cursor-pointer items-center gap-2.5 text-[13px] font-medium text-fg">
              <input type="checkbox" [checked]="scheduleMode()" (change)="scheduleMode.set(!scheduleMode())"
                class="rounded border-border accent-primary" />
              Schedule for later
            </label>
            @if (scheduleMode()) {
              <input type="datetime-local" [ngModel]="scheduledAt()" (ngModelChange)="scheduledAt.set($event)"
                class="w-full rounded-[5px] border border-border bg-surface px-3 py-2 text-[13px] text-fg focus:border-primary focus:outline-none" />
            } @else {
              <p class="text-[11px] text-fg-muted">Messages will be sent immediately when you click "Send Broadcast".</p>
            }
          </div>

          <div class="flex justify-between gap-2 pt-2">
            <app-button variant="secondary" (click)="goStep(2)">
              <app-icon name="chevron-left" [size]="3.5" />
              Back
            </app-button>
            <div class="flex gap-2">
              <app-button variant="secondary" [loading]="saving()" (click)="createDraft()">Save as Draft</app-button>
              @if (scheduleMode()) {
                <app-button [loading]="saving()" [disabled]="!scheduledAt()" (click)="createScheduled()">
                  <app-icon name="calendar" [size]="3.5" />
                  Schedule
                </app-button>
              } @else {
                <app-button [loading]="saving()" (click)="createAndSend()">
                  <app-icon name="paper-airplane" [size]="3.5" />
                  Send Broadcast
                </app-button>
              }
            </div>
          </div>
        </div>
      }
    </app-modal>
  `,
})
export class MarketingCreateCampaignModalComponent implements OnInit {
  @Output() closed = new EventEmitter<void>();
  @Output() created = new EventEmitter<void>();

  private readonly broadcastService = inject(BroadcastService);
  private readonly conversationService = inject(ConversationService);
  private readonly contactService = inject(ContactService);
  private readonly marketingService = inject(MarketingService);
  private readonly toast = inject(ToastService);

  step = signal<Step>(1);
  completedStep = signal(0);

  name = signal('');
  scheduleMode = signal(false);
  scheduledAt = signal('');
  contactSearch = '';
  recipientMode = signal<RecipientMode>('contacts');

  templates = signal<WhatsAppTemplateDto[]>([]);
  contacts = signal<Contact[]>([]);
  segments = signal<AudienceSegment[]>([]);
  segmentMembers = signal<AudienceSegmentMember[]>([]);

  loadingTemplates = signal(true);
  loadingContacts = signal(true);
  loadingSegments = signal(true);
  segmentMembersLoading = signal(false);
  saving = signal(false);

  selectedTemplateId = signal<string | null>(null);
  selectedContactIds = signal<Set<string>>(new Set());
  selectedSegmentId = signal<string | null>(null);

  readonly activeTemplates = computed(() =>
    this.templates().filter((t) => t.isActive && !!t.metaTemplateId)
  );

  readonly selectedTemplate = computed(() =>
    this.templates().find((t) => t.id === this.selectedTemplateId()) ?? null
  );

  readonly contactsWithPhone = computed(() => this.contacts().filter((c) => !!c.phone));

  readonly filteredContacts = computed(() => {
    const q = this.contactSearch.trim().toLowerCase();
    if (!q) return this.contactsWithPhone();
    return this.contactsWithPhone().filter((c) =>
      `${c.firstName} ${c.lastName} ${c.phone ?? ''} ${c.companyName}`.toLowerCase().includes(q)
    );
  });

  readonly allFilteredSelected = computed(() => {
    const f = this.filteredContacts();
    return f.length > 0 && f.every((c) => this.selectedContactIds().has(c.id));
  });

  readonly selectedSegmentName = computed(() =>
    this.segments().find((s) => s.id === this.selectedSegmentId())?.name ?? ''
  );

  readonly recipientCount = computed(() => {
    if (this.recipientMode() === 'segment') return this.segmentMembers().length;
    return this.selectedContactIds().size;
  });

  readonly canProceedStep1 = computed(() => !!this.name().trim() && !!this.selectedTemplateId());

  readonly canProceedStep2 = computed(() => {
    if (this.recipientMode() === 'segment') return !!this.selectedSegmentId() && this.segmentMembers().length > 0;
    return this.selectedContactIds().size > 0;
  });

  readonly stepTitle = computed(() => {
    const titles: Record<Step, string> = {
      1: 'New Campaign — Template',
      2: 'New Campaign — Recipients',
      3: 'New Campaign — Review',
    };
    return titles[this.step()];
  });

  async ngOnInit(): Promise<void> {
    const [templates, contacts, segments] = await Promise.allSettled([
      this.conversationService.getWhatsAppTemplates(),
      this.contactService.getAll(),
      this.marketingService.getSegments(),
    ]);
    if (templates.status === 'fulfilled') this.templates.set(templates.value);
    if (contacts.status === 'fulfilled') this.contacts.set(contacts.value);
    if (segments.status === 'fulfilled') this.segments.set(segments.value);
    this.loadingTemplates.set(false);
    this.loadingContacts.set(false);
    this.loadingSegments.set(false);
  }

  goStep(s: Step): void {
    this.completedStep.update((prev) => Math.max(prev, this.step() - 1));
    this.step.set(s);
  }

  toggleContact(id: string): void {
    this.selectedContactIds.update((set) => {
      const next = new Set(set);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });
  }

  toggleSelectAll(): void {
    const f = this.filteredContacts();
    if (this.allFilteredSelected()) {
      this.selectedContactIds.update((set) => {
        const next = new Set(set);
        f.forEach((c) => next.delete(c.id));
        return next;
      });
    } else {
      this.selectedContactIds.update((set) => {
        const next = new Set(set);
        f.forEach((c) => next.add(c.id));
        return next;
      });
    }
  }

  async selectSegment(seg: AudienceSegment): Promise<void> {
    this.selectedSegmentId.set(seg.id);
    this.segmentMembersLoading.set(true);
    try {
      this.segmentMembers.set(await this.marketingService.getSegmentMembers(seg.id));
    } finally {
      this.segmentMembersLoading.set(false);
    }
  }

  private buildRecipients() {
    if (this.recipientMode() === 'segment') {
      return this.segmentMembers().map((m) => ({
        phone: m.phone,
        contactName: m.contactName,
        contactId: m.contactId ?? null,
      }));
    }
    return this.contacts()
      .filter((c) => this.selectedContactIds().has(c.id) && !!c.phone)
      .map((c) => ({
        phone: c.phone!,
        contactName: `${c.firstName} ${c.lastName}`.trim(),
        contactId: c.id,
      }));
  }

  private buildRequest() {
    const tmpl = this.selectedTemplate()!;
    return {
      name: this.name().trim(),
      channel: 'WhatsApp',
      templateId: tmpl.id,
      templateName: tmpl.name,
      recipients: this.buildRecipients(),
      scheduledAt: (this.scheduleMode() && this.scheduledAt())
        ? new Date(this.scheduledAt()).toISOString()
        : null,
    };
  }

  async createDraft(): Promise<void> {
    if (!this.selectedTemplate()) return;
    this.saving.set(true);
    try {
      await this.broadcastService.create(this.buildRequest());
      this.toast.success('Campaign saved as draft.');
      this.created.emit();
    } catch {
      this.toast.error('Could not save campaign. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  async createScheduled(): Promise<void> {
    if (!this.selectedTemplate() || !this.scheduledAt()) return;
    this.saving.set(true);
    try {
      await this.broadcastService.create(this.buildRequest());
      this.toast.success('Campaign scheduled.');
      this.created.emit();
    } catch {
      this.toast.error('Could not schedule campaign. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  async createAndSend(): Promise<void> {
    if (!this.selectedTemplate()) return;
    this.saving.set(true);
    try {
      const id = await this.broadcastService.create(this.buildRequest());
      await this.broadcastService.send(id);
      this.toast.success('Campaign started — messages are being sent.');
      this.created.emit();
    } catch {
      this.toast.error('Could not start campaign. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }
}
