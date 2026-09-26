import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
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

// Mirrors STAGE_TONES' order (Qualification/Proposal/Negotiation only — Won/Lost
// never appear in pipelineByStage, which is open-deals-only) as flat hex, since
// Chart.js draws to a <canvas> and can't resolve the app's CSS custom properties.
const STAGE_CHART_COLORS: Record<string, string> = {
  Qualification: '#9498b0',
  Proposal: '#4f46e5',
  Negotiation: '#d97706',
};
const SOURCE_CHART_PALETTE = ['#4f46e5', '#16a34a', '#7c3aed', '#d97706', '#0ea5e9', '#db2777'];

const CLOSING_SOON_DAYS = 7;

@Component({
  selector: 'app-crm-dashboard',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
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

  readonly hasPipelineChartData = computed(() => this.totalOpenDeals() > 0);
  readonly hasLeadSourceData = computed(() => this.leads().length > 0);

  readonly pipelineStageChartData = computed<ChartData<'doughnut'>>(() => {
    const stages = this.pipelineByStage().filter((s) => s.count > 0);
    return {
      labels: stages.map((s) => s.stage),
      datasets: [{
        data: stages.map((s) => s.count),
        backgroundColor: stages.map((s) => STAGE_CHART_COLORS[s.stage] ?? '#9498b0'),
        borderWidth: 0,
        hoverOffset: 6,
      }],
    };
  });

  readonly doughnutChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  // How leads actually arrive — the one breakdown this dashboard doesn't already
  // show anywhere else (unlike pipeline-by-stage, which the "Won/Lost" stat cards
  // partially cover already).
  readonly leadSourceChartData = computed<ChartData<'bar'>>(() => {
    const counts = new Map<string, number>();
    for (const lead of this.leads()) {
      counts.set(lead.source, (counts.get(lead.source) ?? 0) + 1);
    }
    const entries = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: entries.map(([source]) => source),
      datasets: [{
        label: 'Leads',
        data: entries.map(([, count]) => count),
        backgroundColor: entries.map((_, i) => SOURCE_CHART_PALETTE[i % SOURCE_CHART_PALETTE.length]),
        borderRadius: 6,
        maxBarThickness: 36,
      }],
    };
  });

  readonly barChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
      x: { grid: { display: false } },
    },
  };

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
