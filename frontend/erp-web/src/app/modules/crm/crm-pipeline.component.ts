import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/toast/toast.service';
import { OrgUser, UsersService } from '../team/users.service';
import { Contact, ContactService } from './contacts/contact.service';
import { Opportunity, OpportunityService } from './opportunities/opportunity.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

const STAGE_TONES: Record<string, BadgeTone> = {
  Qualification: 'neutral',
  Proposal: 'primary',
  Negotiation: 'warning',
  Won: 'success',
  Lost: 'danger',
};

const STAGE_PROBABILITY: Record<string, number> = {
  Qualification: 20,
  Proposal: 40,
  Negotiation: 70,
  Won: 100,
  Lost: 0,
};

const OPEN_STAGE_ORDER = ['Qualification', 'Proposal', 'Negotiation'];
const BOARD_STAGES = ['Qualification', 'Proposal', 'Negotiation', 'Won', 'Lost'];

@Component({
  selector: 'app-crm-pipeline',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, RouterLink,
    BadgeComponent, ButtonComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent,
    OrgCurrencyPipe],
  templateUrl: './crm-pipeline.component.html',
})
export class CrmPipelineComponent implements OnInit {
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
  mineOnly = signal(false);
  actingId = signal<string | null>(null);

  draggingId = signal<string | null>(null);
  dragOverStage = signal<string | null>(null);
  selectedDeal = signal<Opportunity | null>(null);

  readonly boardStages = BOARD_STAGES;

  readonly visibleOpportunities = computed(() => {
    const mine = this.mineOnly();
    const myUserId = this.auth.userId();
    return this.opportunities().filter((o) => !mine || o.ownerId === myUserId);
  });

  readonly columns = computed(() =>
    BOARD_STAGES.map((stage) => {
      const items = this.visibleOpportunities().filter((o) => o.stage === stage);
      const totalValue = items.reduce((sum, o) => sum + o.estimatedValue, 0);
      const weightedValue = stage !== 'Lost' ? totalValue * (STAGE_PROBABILITY[stage] / 100) : 0;
      return { stage, items, totalValue, weightedValue };
    }),
  );

  readonly forecastStats = computed(() => {
    const cols = this.columns();
    const openCols = cols.filter((c) => c.stage !== 'Won' && c.stage !== 'Lost');
    const totalPipeline = openCols.reduce((sum, c) => sum + c.totalValue, 0);
    const totalWeighted = openCols.reduce((sum, c) => sum + c.weightedValue, 0);
    const wonValue = cols.find((c) => c.stage === 'Won')?.totalValue ?? 0;
    const openCount = openCols.reduce((sum, c) => sum + c.items.length, 0);
    return { totalPipeline, totalWeighted, wonValue, openCount };
  });

  readonly winRate = computed(() => {
    const all = this.opportunities();
    const won = all.filter((o) => o.stage === 'Won').length;
    const lost = all.filter((o) => o.stage === 'Lost').length;
    return won + lost === 0 ? 0 : Math.round((won / (won + lost)) * 100);
  });

  readonly avgDealSize = computed(() => {
    const open = this.visibleOpportunities().filter((o) => o.stage !== 'Won' && o.stage !== 'Lost');
    if (open.length === 0) return 0;
    return Math.round(open.reduce((s, o) => s + o.estimatedValue, 0) / open.length);
  });

  readonly dealsThisMonth = computed(() => {
    const start = new Date();
    start.setDate(1); start.setHours(0, 0, 0, 0);
    return this.opportunities().filter((o) => new Date(o.createdAt) >= start).length;
  });

  readonly avgDaysToClose = computed(() => {
    const won = this.opportunities().filter((o) => o.stage === 'Won' && o.expectedCloseDate);
    if (won.length === 0) return 0;
    const total = won.reduce((s, o) => {
      return s + Math.abs((new Date(o.expectedCloseDate!).getTime() - new Date(o.createdAt).getTime()) / 86400000);
    }, 0);
    return Math.round(total / won.length);
  });

  selectedContactName = computed(() => {
    const deal = this.selectedDeal();
    if (!deal) return '';
    return this.contactName(deal.contactId);
  });

  nextStageForSelected = computed(() => {
    const deal = this.selectedDeal();
    if (!deal) return null;
    const idx = OPEN_STAGE_ORDER.indexOf(deal.stage);
    return idx >= 0 && idx < OPEN_STAGE_ORDER.length - 1 ? OPEN_STAGE_ORDER[idx + 1] : null;
  });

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
    return contact ? `${contact.firstName} ${contact.lastName}` : '';
  }

  ownerInitials(ownerId: string | null): string {
    if (!ownerId) return '?';
    const user = this.users().find((u) => u.id === ownerId);
    return user ? `${user.firstName[0]}${user.lastName[0]}`.toUpperCase() : '?';
  }

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  stageProbability(stage: string): number {
    return STAGE_PROBABILITY[stage] ?? 0;
  }

  probabilityBarColor(prob: number): string {
    if (prob >= 70) return 'bg-emerald-500';
    if (prob >= 40) return 'bg-amber-500';
    return 'bg-red-400';
  }

  isOpen(opportunity: Opportunity): boolean {
    return opportunity.stage !== 'Won' && opportunity.stage !== 'Lost';
  }

  columnClasses(stage: string): string {
    const base = 'w-72 shrink-0 rounded-2xl border p-3 transition-colors duration-150';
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
      await this.markWon(opportunity);
    } else if (targetStage === 'Lost') {
      if (!this.isOpen(opportunity)) return;
      await this.markLost(opportunity);
    } else if (this.nextOpenStage(opportunity.stage) === targetStage) {
      await this.advanceStage(opportunity);
    } else {
      this.toast.error('Deals move forward one stage at a time — drop on Won or Lost to close.');
    }
  }

  private nextOpenStage(stage: string): string | null {
    const index = OPEN_STAGE_ORDER.indexOf(stage);
    if (index < 0 || index === OPEN_STAGE_ORDER.length - 1) return null;
    return OPEN_STAGE_ORDER[index + 1];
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

  async markWon(opportunity: Opportunity): Promise<void> {
    this.actingId.set(opportunity.id);
    try {
      await this.opportunityService.markWon(opportunity.id);
      this.toast.success(`${opportunity.title} marked as won!`);
      await this.refresh();
    } catch {
      this.toast.error('Could not mark this opportunity as won.');
    } finally {
      this.actingId.set(null);
    }
  }

  async markLost(opportunity: Opportunity): Promise<void> {
    this.actingId.set(opportunity.id);
    try {
      await this.opportunityService.markLost(opportunity.id);
      this.toast.info(`${opportunity.title} marked as lost.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not mark this opportunity as lost.');
    } finally {
      this.actingId.set(null);
    }
  }
}
