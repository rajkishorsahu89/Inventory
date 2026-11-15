import { CurrencyPipe } from '@angular/common';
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
import { AiInsightBarComponent } from '../../../shared/components/ai-insight-bar.component';
import { CrmSearchOverlayComponent } from '../crm-search-overlay.component';
import { Contact, ContactService } from '../contacts/contact.service';
import { AddLeadModalComponent } from '../leads/add-lead-modal.component';
import { Lead, LeadService } from '../leads/lead.service';
import { OrgUser, UsersService } from '../../team/users.service';
import { Opportunity, OpportunityService, PipelineStageSummary } from '../opportunities/opportunity.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';
import { CrmActivity, CrmActivityService } from '../activities/crm-activity.service';
import { EmailSequence, EmailSequenceService, SequenceEnrollment } from '../sequences/email-sequence.service';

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
    CurrencyPipe, RouterLink,
    AiInsightBarComponent, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
    AddLeadModalComponent, CrmSearchOverlayComponent,
    OrgCurrencyPipe,
  ],
  templateUrl: './crm-dashboard.component.html',
})
export class CrmDashboardComponent implements OnInit {
  private readonly leadService = inject(LeadService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly contactService = inject(ContactService);
  private readonly opportunityService = inject(OpportunityService);
  private readonly activityService = inject(CrmActivityService);
  private readonly sequenceService = inject(EmailSequenceService);
  private readonly usersService = inject(UsersService);

  loading = signal(true);
  addingLead = signal(false);
  showSearch = signal(false);

  leads = signal<Lead[]>([]);
  contacts = signal<Contact[]>([]);
  opportunities = signal<Opportunity[]>([]);
  pipelineByStage = signal<PipelineStageSummary[]>([]);
  activities = signal<CrmActivity[]>([]);
  topSequences = signal<{ seq: EmailSequence; activeEnrollments: number }[]>([]);
  users = signal<OrgUser[]>([]);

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

  readonly insightTitle = computed(() =>
    `Pipeline Overview · ${this.leads().length} lead${this.leads().length !== 1 ? 's' : ''}, ${this.totalOpenDeals()} open deal${this.totalOpenDeals() !== 1 ? 's' : ''}`
  );

  readonly insightBody = computed(() => {
    const qualified = this.leads().filter((l) => l.status === 'Qualified').length;
    const closing = this.closingSoon().length;
    const newLeads = this.newLeads().length;
    const rate = this.leads().length > 0
      ? Math.round((this.leads().filter((l) => l.status === 'Converted').length / this.leads().length) * 100)
      : 0;
    return `${qualified} leads ready to convert · ${closing} deal${closing !== 1 ? 's' : ''} closing this week · ${newLeads} new leads uncontacted · ${rate}% overall conversion rate`;
  });

  readonly insightChips = computed(() => {
    const qualified = this.leads().filter((l) => l.status === 'Qualified').length;
    const pipelineValue = this.totalPipelineValue();
    const formatted = pipelineValue >= 100000 ? `${this.orgCurrency.symbol()}${(pipelineValue / 100000).toFixed(1)}L` : `${this.orgCurrency.symbol()}${(pipelineValue / 1000).toFixed(0)}K`;
    return [
      `${qualified} qualified leads`,
      `${this.totalOpenDeals()} open deals`,
      `${this.closingSoon().length} closing soon`,
      `${formatted} pipeline`,
    ];
  });

  readonly leadsByStatus = computed(() => {
    const statuses = ['New', 'Contacted', 'Qualified', 'Converted'];
    const total = this.leads().length || 1;
    const map = new Map<string, number>();
    for (const lead of this.leads()) map.set(lead.status, (map.get(lead.status) ?? 0) + 1);
    return statuses.map((s) => ({ status: s, count: map.get(s) ?? 0, pct: Math.round(((map.get(s) ?? 0) / total) * 100) }));
  });

  // Won / lost stats
  readonly wonOpportunities = computed(() => this.opportunities().filter((o) => o.stage === 'Won'));
  readonly lostOpportunities = computed(() => this.opportunities().filter((o) => o.stage === 'Lost'));
  readonly closedOpportunities = computed(() => this.wonOpportunities().length + this.lostOpportunities().length);
  readonly winRate = computed(() => {
    const closed = this.closedOpportunities();
    return closed > 0 ? Math.round((this.wonOpportunities().length / closed) * 100) : 0;
  });
  readonly wonValue = computed(() => this.wonOpportunities().reduce((s, o) => s + o.estimatedValue, 0));

  readonly topReps = computed(() => {
    const won = this.wonOpportunities();
    if (won.length === 0) return [];
    const repMap = new Map<string, { name: string; count: number; value: number }>();
    for (const opp of won) {
      const uid = opp.ownerId ?? '__unassigned__';
      const user = this.users().find(u => u.id === opp.ownerId);
      const name = user ? `${user.firstName} ${user.lastName}` : (opp.ownerId ? 'Unknown' : 'Unassigned');
      const existing = repMap.get(uid) ?? { name, count: 0, value: 0 };
      repMap.set(uid, { name, count: existing.count + 1, value: existing.value + opp.estimatedValue });
    }
    return [...repMap.values()]
      .sort((a, b) => b.value - a.value)
      .slice(0, 5);
  });

  // Lead conversion funnel — cumulative: each stage includes all leads that reached OR passed it
  readonly funnelStages = computed(() => {
    const all = this.leads();
    const passedNew       = all.length;
    const passedContacted = all.filter((l) => ['Contacted','Qualified','Converted'].includes(l.status)).length;
    const passedQualified = all.filter((l) => ['Qualified','Converted'].includes(l.status)).length;
    const converted       = all.filter((l) => l.status === 'Converted').length;
    const counts = [
      { label: 'New leads',  count: passedNew,       color: '#4f46e5' },
      { label: 'Contacted',  count: passedContacted, color: '#7c3aed' },
      { label: 'Qualified',  count: passedQualified, color: '#0ea5e9' },
      { label: 'Converted',  count: converted,       color: '#16a34a' },
    ];
    return counts.map((s, i) => ({
      ...s,
      pct:     passedNew > 0 ? Math.round((s.count / passedNew) * 100) : 0,
      dropOff: i > 0 && counts[i - 1].count > 0
        ? Math.round(((counts[i - 1].count - s.count) / counts[i - 1].count) * 100)
        : 0,
    }));
  });

  // Activity volume — last 4 weeks, grouped by type × week
  readonly activityVolumeChartData = computed<ChartData<'bar'>>(() => {
    const now = new Date();
    const weekLabels: string[] = [];
    for (let i = 3; i >= 0; i--) {
      const d = new Date(now);
      d.setDate(d.getDate() - i * 7);
      weekLabels.push(`W${4 - i}`);
    }
    const types: { key: string; color: string }[] = [
      { key: 'Call',    color: '#4f46e5' },
      { key: 'Email',   color: '#0ea5e9' },
      { key: 'Meeting', color: '#16a34a' },
    ];
    return {
      labels: weekLabels,
      datasets: types.map((t) => ({
        label: t.key,
        data: Array.from({ length: 4 }, (_, wi) => {
          const weekStart = new Date(now);
          weekStart.setDate(weekStart.getDate() - (3 - wi) * 7 - 6);
          weekStart.setHours(0, 0, 0, 0);
          const weekEnd = new Date(weekStart);
          weekEnd.setDate(weekEnd.getDate() + 7);
          return this.activities().filter((a) => {
            const d = new Date(a.occurredAt);
            return a.type === t.key && d >= weekStart && d < weekEnd;
          }).length;
        }),
        backgroundColor: t.color,
        borderRadius: 4,
        maxBarThickness: 24,
      })),
    };
  });

  readonly activityVolumeChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, padding: 12, font: { size: 11 } } } },
    scales: {
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' }, stacked: false },
      x: { grid: { display: false } },
    },
  };

  readonly totalActivities = computed(() => this.activities().length);
  readonly callCount    = computed(() => this.activities().filter((a) => a.type === 'Call').length);
  readonly emailCount   = computed(() => this.activities().filter((a) => a.type === 'Email').length);
  readonly meetingCount = computed(() => this.activities().filter((a) => a.type === 'Meeting').length);

  // Monthly won deals — last 6 months, keyed on createdAt (best date available)
  readonly monthlyWonChartData = computed<ChartData<'bar'>>(() => {
    const now = new Date();
    const months: string[] = [];
    const values: number[] = [];
    for (let i = 5; i >= 0; i--) {
      const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
      months.push(d.toLocaleString('default', { month: 'short' }));
      const total = this.wonOpportunities()
        .filter((o) => {
          const created = new Date(o.createdAt);
          return created.getFullYear() === d.getFullYear() && created.getMonth() === d.getMonth();
        })
        .reduce((s, o) => s + o.estimatedValue, 0);
      values.push(total);
    }
    return {
      labels: months,
      datasets: [{
        label: 'Won value',
        data: values,
        backgroundColor: '#16a34a',
        borderRadius: 6,
        maxBarThickness: 40,
      }],
    };
  });

  readonly monthlyWonChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: { callbacks: { label: (ctx) => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN')}` } },
    },
    scales: {
      y: { ticks: { callback: (v) => `${this.orgCurrency.symbol()}${Number(v).toLocaleString('en-IN')}` }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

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

  async refresh(): Promise<void> {
    await this.ngOnInit();
  }

  async ngOnInit(): Promise<void> {
    const [leads, contacts, opportunities, pipelineByStage, users] = await Promise.allSettled([
      this.leadService.getAll(),
      this.contactService.getAll(),
      this.opportunityService.getAll(),
      this.opportunityService.getPipelineByStage(),
      this.usersService.getAll(),
    ]);

    if (leads.status === 'fulfilled') this.leads.set(leads.value);
    if (contacts.status === 'fulfilled') this.contacts.set(contacts.value);
    if (opportunities.status === 'fulfilled') this.opportunities.set(opportunities.value);
    if (pipelineByStage.status === 'fulfilled') this.pipelineByStage.set(pipelineByStage.value);
    if (users.status === 'fulfilled') this.users.set(users.value);

    this.loading.set(false);

    // Load secondary data after the page is already visible
    this.loadSecondary();
  }

  private async loadSecondary(): Promise<void> {
    const allLeads       = this.leads();
    const allOpps        = this.opportunities();
    const allContacts    = this.contacts();

    // Activities (lazy — fetches per-entity, accept the cost for richer insight)
    const acts = await this.activityService.getAll(allLeads, allOpps, allContacts).catch(() => [] as CrmActivity[]);
    this.activities.set(acts);

    // Top 3 active sequences with their live enrollment counts
    const seqs = await this.sequenceService.getAll().catch(() => [] as EmailSequence[]);
    const active = seqs.filter((s) => s.isActive).slice(0, 3);
    const withCounts = await Promise.all(
      active.map(async (seq) => {
        const enrollments = await this.sequenceService.getEnrollments(seq.id).catch(() => [] as SequenceEnrollment[]);
        return { seq, activeEnrollments: enrollments.filter((e) => e.status === 'Active').length };
      }),
    );
    this.topSequences.set(withCounts);
  }

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  contactName(contactId: string): string {
    const contact = this.contacts().find((c) => c.id === contactId);
    return contact ? `${contact.firstName} ${contact.lastName}` : 'Unknown contact';
  }
}
