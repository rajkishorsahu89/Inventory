import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Contact, ContactService } from '../contacts/contact.service';
import { Opportunity, OpportunityService } from './opportunity.service';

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
  imports: [CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './opportunities.component.html',
})
export class OpportunitiesComponent implements OnInit {
  private readonly opportunityService = inject(OpportunityService);
  private readonly contactService = inject(ContactService);
  private readonly toast = inject(ToastService);

  opportunities = signal<Opportunity[]>([]);
  contacts = signal<Contact[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);

  readonly boardStages = BOARD_STAGES;
  viewMode = signal<'board' | 'list'>('board');
  draggingId = signal<string | null>(null);
  dragOverStage = signal<string | null>(null);

  columns = computed(() => {
    const opportunities = this.opportunities();
    return this.boardStages.map((stage) => ({
      stage,
      items: opportunities.filter((o) => o.stage === stage),
    }));
  });

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [opportunities, contacts] = await Promise.all([this.opportunityService.getAll(), this.contactService.getAll()]);
      this.opportunities.set(opportunities);
      this.contacts.set(contacts);
    } finally {
      this.loading.set(false);
    }
  }

  contactName(contactId: string): string {
    const contact = this.contacts().find((c) => c.id === contactId);
    return contact ? `${contact.firstName} ${contact.lastName}` : 'Unknown contact';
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

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  columnClasses(stage: string): string {
    const base = 'w-64 shrink-0 rounded-2xl border p-3 transition-colors';
    return this.dragOverStage() === stage
      ? `${base} border-primary/40 bg-primary-bg/40 ring-2 ring-primary/30`
      : `${base} border-border/70 bg-surface-hover/40`;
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
      this.toast.error('Deals move forward one stage at a time — drop on Won or Lost to close instead.');
    }
  }

  private nextOpenStage(stage: string): string | null {
    const index = OPEN_STAGE_ORDER.indexOf(stage);
    if (index < 0 || index === OPEN_STAGE_ORDER.length - 1) return null;
    return OPEN_STAGE_ORDER[index + 1];
  }
}
