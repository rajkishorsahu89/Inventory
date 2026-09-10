import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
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
}
