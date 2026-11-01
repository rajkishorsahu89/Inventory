import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { AiInsightBarComponent } from '../../../shared/components/ai-insight-bar.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { AuthService } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import { OrgUser, UsersService } from '../../team/users.service';
import { Contact, ContactService } from '../contacts/contact.service';
import { EditOpportunityModalComponent } from './edit-opportunity-modal.component';
import { Opportunity, OpportunityService } from './opportunity.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const PAGE_SIZE = 20;

const STAGE_TONES: Record<string, BadgeTone> = {
  Qualification: 'neutral',
  Proposal: 'primary',
  Negotiation: 'warning',
  Won: 'success',
  Lost: 'danger',
};

// Mirrors Opportunity.OpenStageOrder in the domain (Qualification -> Proposal ->
// Negotiation) — the board only lets a drag land somewhere the backend actually
// allows: one step forward, or straight to Won/Lost from any open stage. Nothing
// here relaxes that invariant; an invalid drop is just rejected client-side with
// an explanation instead of round-tripping to the API for an error.
const OPEN_STAGE_ORDER = ['Qualification', 'Proposal', 'Negotiation'];
const BOARD_STAGES = ['Qualification', 'Proposal', 'Negotiation', 'Won', 'Lost'];

@Component({
  selector: 'app-opportunities',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink,
    AiInsightBarComponent, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, EditOpportunityModalComponent,
    IconComponent, InputComponent, ModalComponent, PageHeaderComponent, PaginationComponent, SelectComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe],
  templateUrl: './opportunities.component.html',
})
export class OpportunitiesComponent implements OnInit {
  private readonly opportunityService = inject(OpportunityService);
  private readonly contactService = inject(ContactService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthService);
  readonly orgCurrency = inject(OrgCurrencyService);

  opportunities = signal<Opportunity[]>([]);
  contacts = signal<Contact[]>([]);
  users = signal<OrgUser[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  reassigningId = signal<string | null>(null);
  editingOpportunity = signal<Opportunity | null>(null);

  showAddModal = signal(false);
  addSaving = signal(false);
  addError = signal('');
  addForm = { contactId: '', title: '', estimatedValue: 0, expectedCloseDate: '' };

  confirmAction = signal<{ opportunity: Opportunity; action: 'won' | 'lost' | 'advance' } | null>(null);

  readonly contactOptions = computed<SelectOption[]>(() =>
    this.contacts().map((c) => ({ value: c.id, label: `${c.firstName} ${c.lastName} — ${c.companyName}` }))
  );

  mineOnly = signal(false);
  stageFilter = signal<'All' | 'Open' | 'Won' | 'Lost'>('All');

  readonly boardStages = BOARD_STAGES;
  readonly stageFilterOptions: { value: 'All' | 'Open' | 'Won' | 'Lost'; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Open', label: 'Open' },
    { value: 'Won', label: 'Won' },
    { value: 'Lost', label: 'Lost' },
  ];

  viewMode = signal<'board' | 'list'>('board');
  draggingId = signal<string | null>(null);
  dragOverStage = signal<string | null>(null);

  readonly ownerOptions = computed(() => [
    { value: '', label: 'Unassigned' },
    ...this.users().map((u) => ({ value: u.id, label: `${u.firstName} ${u.lastName}` })),
  ]);

  visibleOpportunities = computed(() => {
    const mine = this.mineOnly();
    const myUserId = this.auth.userId();
    const filter = this.stageFilter();
    return this.opportunities().filter((o) => {
      if (mine && o.ownerId !== myUserId) return false;
      if (filter === 'Open') return o.stage !== 'Won' && o.stage !== 'Lost';
      if (filter === 'Won') return o.stage === 'Won';
      if (filter === 'Lost') return o.stage === 'Lost';
      return true;
    });
  });

  columns = computed(() => {
    const opportunities = this.visibleOpportunities();
    return this.boardStages.map((stage) => {
      const items = opportunities.filter((o) => o.stage === stage);
      const totalValue = items.reduce((sum, o) => sum + o.estimatedValue, 0);
      return { stage, items, totalValue };
    });
  });

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedOpportunities = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.visibleOpportunities().slice(start, start + this.pageSize);
  });

  readonly openDealsCount = computed(() =>
    this.opportunities().filter((o) => o.stage !== 'Won' && o.stage !== 'Lost').length
  );

  readonly totalPipelineValue = computed(() =>
    this.opportunities()
      .filter((o) => o.stage !== 'Won' && o.stage !== 'Lost')
      .reduce((s, o) => s + o.estimatedValue, 0)
  );

  readonly pipelineValueFormatted = computed(() => this.orgCurrency.abbr(this.totalPipelineValue()));

  readonly wonDealsCount = computed(() =>
    this.opportunities().filter((o) => o.stage === 'Won').length
  );

  readonly winRatePct = computed(() => {
    const closed = this.opportunities().filter((o) => o.stage === 'Won' || o.stage === 'Lost').length;
    return closed === 0 ? 0 : Math.round((this.wonDealsCount() / closed) * 100);
  });

  readonly insightTitle = computed(() => {
    const open = this.opportunities().filter((o) => o.stage !== 'Won' && o.stage !== 'Lost').length;
    return `Deal Intelligence · ${open} open deal${open !== 1 ? 's' : ''}`;
  });

  readonly insightBody = computed(() => {
    const open = this.opportunities().filter((o) => o.stage !== 'Won' && o.stage !== 'Lost');
    const won = this.opportunities().filter((o) => o.stage === 'Won').length;
    const negotiation = open.filter((o) => o.stage === 'Negotiation').length;
    const totalValue = open.reduce((sum, o) => sum + o.estimatedValue, 0);
    const formatted = totalValue >= 100000 ? `${this.orgCurrency.symbol()}${(totalValue / 100000).toFixed(1)}L` : `${this.orgCurrency.symbol()}${(totalValue / 1000).toFixed(0)}K`;
    return `${negotiation} in negotiation · ${won} deals won · ${formatted} total open pipeline value`;
  });

  readonly insightChips = computed(() => {
    const open = this.opportunities().filter((o) => o.stage !== 'Won' && o.stage !== 'Lost');
    const won = this.opportunities().filter((o) => o.stage === 'Won').length;
    const negotiation = open.filter((o) => o.stage === 'Negotiation').length;
    return [
      `${open.length} open`,
      `${negotiation} in negotiation`,
      `${won} won`,
    ];
  });

  constructor() {
    // A new "mine only" toggle can easily leave `page` pointing past the end
    // of the now-smaller list — snap back to page 1 whenever it changes.
    effect(() => {
      this.visibleOpportunities();
      this.page.set(1);
    });
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [opportunities, contacts, users] = await Promise.all([
        this.opportunityService.getAll(),
        this.contactService.getAll(),
        this.usersService.getAll().catch(() => [] as OrgUser[]),
      ]);
      this.opportunities.set(opportunities);
      this.contacts.set(contacts);
      this.users.set(users);
    } finally {
      this.loading.set(false);
    }
  }

  contactName(contactId: string): string {
    const contact = this.contacts().find((c) => c.id === contactId);
    return contact ? `${contact.firstName} ${contact.lastName}` : 'Unknown contact';
  }

  ownerName(opportunity: Opportunity): string {
    if (!opportunity.ownerId) return 'Unassigned';
    const user = this.users().find((u) => u.id === opportunity.ownerId);
    return user ? `${user.firstName} ${user.lastName}` : 'Unassigned';
  }

  async reassign(opportunity: Opportunity, newOwnerId: string): Promise<void> {
    this.reassigningId.set(opportunity.id);
    try {
      await this.opportunityService.reassign(opportunity.id, newOwnerId || null);
      this.opportunities.update((list) =>
        list.map((o) => (o.id === opportunity.id ? { ...o, ownerId: newOwnerId || null } : o)),
      );
      this.toast.success(`Reassigned ${opportunity.title}.`);
    } catch {
      this.toast.error('Could not reassign this opportunity.');
    } finally {
      this.reassigningId.set(null);
    }
  }

  isOpen(opportunity: Opportunity): boolean {
    return opportunity.stage !== 'Won' && opportunity.stage !== 'Lost';
  }

  async advanceStage(opportunity: Opportunity): Promise<void> {
    this.actingId.set(opportunity.id);
    try {
      await this.opportunityService.advanceStage(opportunity.id);
      this.toast.success(`${opportunity.title} moved to the next stage.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not advance this opportunity.');
    } finally {
      this.actingId.set(null);
    }
  }

  openConfirmWon(opportunity: Opportunity): void {
    this.confirmAction.set({ opportunity, action: 'won' });
  }

  openConfirmLost(opportunity: Opportunity): void {
    this.confirmAction.set({ opportunity, action: 'lost' });
  }

  openConfirmAdvance(opportunity: Opportunity): void {
    this.confirmAction.set({ opportunity, action: 'advance' });
  }

  confirmActionLabel(): string {
    const a = this.confirmAction()?.action;
    if (a === 'won') return 'Mark as Won';
    if (a === 'lost') return 'Mark as Lost';
    return 'Advance Stage';
  }

  confirmActionMessage(): string {
    const c = this.confirmAction();
    if (!c) return '';
    if (c.action === 'won') return `Mark "${c.opportunity.title}" as won? This closes the deal.`;
    if (c.action === 'lost') return `Mark "${c.opportunity.title}" as lost? This closes the deal.`;
    return `Advance "${c.opportunity.title}" to the next stage?`;
  }

  async confirmCloseOpportunity(): Promise<void> {
    const c = this.confirmAction();
    if (!c) return;
    this.actingId.set(c.opportunity.id);
    this.confirmAction.set(null);
    try {
      if (c.action === 'won') {
        await this.opportunityService.markWon(c.opportunity.id);
        this.toast.success(`${c.opportunity.title} marked as won!`);
      } else if (c.action === 'lost') {
        await this.opportunityService.markLost(c.opportunity.id);
        this.toast.info(`${c.opportunity.title} marked as lost.`);
      } else {
        await this.opportunityService.advanceStage(c.opportunity.id);
        this.toast.success(`${c.opportunity.title} moved to the next stage.`);
      }
      await this.refresh();
    } catch {
      this.toast.error(`Could not update this opportunity.`);
    } finally {
      this.actingId.set(null);
    }
  }

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  openAddModal(): void {
    this.addForm = {
      contactId: this.contactOptions()[0]?.value ?? '',
      title: '',
      estimatedValue: 0,
      expectedCloseDate: '',
    };
    this.addError.set('');
    this.showAddModal.set(true);
  }

  async saveNewOpportunity(): Promise<void> {
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.opportunityService.create({
        contactId: this.addForm.contactId,
        title: this.addForm.title,
        estimatedValue: Number(this.addForm.estimatedValue),
        expectedCloseDate: this.addForm.expectedCloseDate || null,
      });
      this.toast.success(`${this.addForm.title} added.`);
      this.showAddModal.set(false);
      await this.refresh();
    } catch {
      this.addError.set('Could not create this opportunity — check the details and try again.');
    } finally {
      this.addSaving.set(false);
    }
  }

  stageProbability(stage: string): number {
    switch (stage) {
      case 'Qualification': return 20;
      case 'Proposal': return 40;
      case 'Negotiation': return 70;
      case 'Won': return 100;
      default: return 0;
    }
  }

  probabilityBarColor(prob: number): string {
    if (prob >= 70) return 'bg-emerald-500';
    if (prob >= 40) return 'bg-amber-500';
    return 'bg-red-400';
  }

  columnClasses(stage: string): string {
    const base = 'w-64 shrink-0 rounded-2xl border p-3 transition-colors';
    if (this.dragOverStage() === stage) {
      return `${base} border-primary/40 bg-primary-bg/40 ring-2 ring-primary/30`;
    }
    if (stage === 'Won') return `${base} border-emerald-500/30 bg-emerald-500/5`;
    if (stage === 'Lost') return `${base} border-red-500/30 bg-red-500/5`;
    return `${base} border-border/70 bg-surface-hover/40`;
  }

  onDragStart(event: DragEvent, opportunity: Opportunity): void {
    this.draggingId.set(opportunity.id);
    event.dataTransfer?.setData('text/plain', opportunity.id);
  }

  onDragEnd(): void {
    this.draggingId.set(null);
    this.dragOverStage.set(null);
  }

  onDragEnterColumn(stage: string): void {
    this.dragOverStage.set(stage);
  }

  async onDrop(targetStage: string): Promise<void> {
    this.dragOverStage.set(null);
    const opportunity = this.opportunities().find((o) => o.id === this.draggingId());
    this.draggingId.set(null);
    if (!opportunity || opportunity.stage === targetStage) return;

    if (targetStage === 'Won') {
      if (!this.isOpen(opportunity)) return;
      this.actingId.set(opportunity.id);
      try { await this.opportunityService.markWon(opportunity.id); this.toast.success(`${opportunity.title} marked as won!`); await this.refresh(); } catch { this.toast.error('Could not mark as won.'); } finally { this.actingId.set(null); }
    } else if (targetStage === 'Lost') {
      if (!this.isOpen(opportunity)) return;
      this.actingId.set(opportunity.id);
      try { await this.opportunityService.markLost(opportunity.id); this.toast.info(`${opportunity.title} marked as lost.`); await this.refresh(); } catch { this.toast.error('Could not mark as lost.'); } finally { this.actingId.set(null); }
    } else if (this.nextOpenStage(opportunity.stage) === targetStage) {
      await this.advanceStage(opportunity);
    } else {
      this.toast.error('Deals move forward one stage at a time — drop on Won or Lost to close instead.');
    }
  }

  private nextOpenStage(stage: string): string | null {
    const index = OPEN_STAGE_ORDER.indexOf(stage);
    if (index < 0 || index === OPEN_STAGE_ORDER.length - 1) return null;
    return OPEN_STAGE_ORDER[index + 1];
  }
}
