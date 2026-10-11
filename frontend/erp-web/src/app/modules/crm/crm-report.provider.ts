import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { ContactService } from './contacts/contact.service';
import { LeadService } from './leads/lead.service';
import { OpportunityService } from './opportunities/opportunity.service';

@Injectable()
export class CrmReportProvider implements AiReportProvider {
  readonly moduleId = 'crm';
  readonly moduleLabel = 'CRM';

  readonly templates: ReportTemplate[] = [
    {
      id: 'pipeline-health',
      label: 'Pipeline Health',
      description: 'Overview of deal stages and pipeline value',
      defaultPrompt: 'Analyse the current sales pipeline health. Highlight stage distribution, bottlenecks, and pipeline value trends.',
    },
    {
      id: 'lead-conversion',
      label: 'Lead Conversion',
      description: 'Lead funnel and conversion rate analysis',
      defaultPrompt: 'Analyse lead conversion rates by source and status. Identify which sources produce the most qualified leads.',
    },
    {
      id: 'win-loss',
      label: 'Win/Loss Analysis',
      description: 'Won vs lost deals breakdown',
      defaultPrompt: 'Analyse win and loss rates across all deals. Identify patterns in deal size, stage, and timing.',
    },
    {
      id: 'contacts-overview',
      label: 'Contacts Overview',
      description: 'Contact engagement and company distribution',
      defaultPrompt: 'Summarise the contact database quality, active vs inactive ratio, and top company distribution.',
    },
    {
      id: 'activity-summary',
      label: 'Activity Summary',
      description: 'Recent CRM activity trends',
      defaultPrompt: 'Summarise CRM activity patterns including call, email and meeting frequency over the past 30 days.',
    },
  ];

  private readonly leadService = inject(LeadService);
  private readonly contactService = inject(ContactService);
  private readonly opportunityService = inject(OpportunityService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const [leads, contacts, opportunities] = await Promise.all([
      this.leadService.getAll().catch(() => []),
      this.contactService.getAll().catch(() => []),
      this.opportunityService.getAll().catch(() => []),
    ]);

    const openOpps = opportunities.filter((o) => o.stage !== 'Won' && o.stage !== 'Lost');
    const wonOpps = opportunities.filter((o) => o.stage === 'Won');
    const lostOpps = opportunities.filter((o) => o.stage === 'Lost');
    const closedCount = wonOpps.length + lostOpps.length;

    const stageMap: Record<string, number> = {};
    for (const o of opportunities) stageMap[o.stage] = (stageMap[o.stage] ?? 0) + 1;

    const sourceMap: Record<string, number> = {};
    for (const l of leads) sourceMap[l.source] = (sourceMap[l.source] ?? 0) + 1;

    return {
      leads: {
        total: leads.length,
        converted: leads.filter((l) => l.status === 'Converted').length,
        bySource: sourceMap,
      },
      contacts: {
        total: contacts.length,
        active: contacts.filter((c) => c.isActive).length,
        inactive: contacts.filter((c) => !c.isActive).length,
      },
      opportunities: {
        total: opportunities.length,
        open: openOpps.length,
        won: wonOpps.length,
        lost: lostOpps.length,
        winRate: closedCount === 0 ? 0 : Math.round((wonOpps.length / closedCount) * 100),
        pipelineValue: openOpps.reduce((s, o) => s + o.estimatedValue, 0),
        wonValue: wonOpps.reduce((s, o) => s + o.estimatedValue, 0),
        byStage: stageMap,
      },
    };
  }
}
