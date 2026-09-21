import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Contact, ContactService } from '../contacts/contact.service';
import { Lead, LeadService } from '../leads/lead.service';
import { Opportunity, OpportunityService, PipelineStageSummary } from '../opportunities/opportunity.service';

const STAGE_TONES: Record<string, BadgeTone> = {
  Qualification: 'neutral',
  Proposal: 'primary',
  Negotiation: 'warning',
  Won: 'success',
  Lost: 'danger',
};

const CLOSING_SOON_DAYS = 7;

@Component({
  selector: 'app-crm-dashboard',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './crm-dashboard.component.html',
})
export class CrmDashboardComponent implements OnInit {
  private readonly leadService = inject(LeadService);
  private readonly contactService = inject(ContactService);
  private readonly opportunityService = inject(OpportunityService);

  loading = signal(true);

  leads = signal<Lead[]>([]);
  contacts = signal<Contact[]>([]);
  opportunities = signal<Opportunity[]>([]);
  pipelineByStage = signal<PipelineStageSummary[]>([]);

  newLeads = computed(() => this.leads().filter((l) => l.status === 'New'));
  activeContacts = computed(() => this.contacts().filter((c) => c.isActive));

  openOpportunities = computed(() => this.opportunities().filter((o) => o.stage !== 'Won' && o.stage !== 'Lost'));

  totalPipelineValue = computed(() => this.pipelineByStage().reduce((sum, s) => sum + s.totalValue, 0));
  totalOpenDeals = computed(() => this.pipelineByStage().reduce((sum, s) => sum + s.count, 0));

  closingSoon = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() + CLOSING_SOON_DAYS);
    return this.openOpportunities()
      .filter((o) => o.expectedCloseDate && new Date(o.expectedCloseDate) <= cutoff)
      .sort((a, b) => (a.expectedCloseDate! < b.expectedCloseDate! ? -1 : 1));
  });

  topOpenDeals = computed(() =>
    [...this.openOpportunities()].sort((a, b) => b.estimatedValue - a.estimatedValue).slice(0, 5),
  );

  async ngOnInit(): Promise<void> {
    const [leads, contacts, opportunities, pipelineByStage] = await Promise.allSettled([
      this.leadService.getAll(),
      this.contactService.getAll(),
      this.opportunityService.getAll(),
      this.opportunityService.getPipelineByStage(),
    ]);

    if (leads.status === 'fulfilled') this.leads.set(leads.value);
    if (contacts.status === 'fulfilled') this.contacts.set(contacts.value);
    if (opportunities.status === 'fulfilled') this.opportunities.set(opportunities.value);
    if (pipelineByStage.status === 'fulfilled') this.pipelineByStage.set(pipelineByStage.value);

    this.loading.set(false);
  }

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  contactName(contactId: string): string {
    const contact = this.contacts().find((c) => c.id === contactId);
    return contact ? `${contact.firstName} ${contact.lastName}` : 'Unknown contact';
  }
}
