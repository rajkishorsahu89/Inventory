import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { MarketingService } from './marketing.service';

@Injectable()
export class MarketingReportProvider implements AiReportProvider {
  readonly moduleId = 'Marketing';
  readonly moduleLabel = 'Marketing';

  readonly templates: ReportTemplate[] = [
    {
      id: 'campaign-performance',
      label: 'Campaign Performance',
      description: 'Delivery rates and campaign outcomes',
      defaultPrompt: 'Analyse the marketing campaign performance. Highlight send volumes, delivery rates, failure patterns, and top-performing campaigns.',
    },
    {
      id: 'audience-insights',
      label: 'Audience Insights',
      description: 'Segment sizes and audience composition',
      defaultPrompt: 'Summarise audience segment sizes and distribution. Identify the largest segments and suggest targeting improvements.',
    },
    {
      id: 'template-usage',
      label: 'Template Usage',
      description: 'Which templates are used most across campaigns',
      defaultPrompt: 'Analyse template usage across all channels. Identify the most reused templates and those that have never been used.',
    },
    {
      id: 'channel-breakdown',
      label: 'Channel Breakdown',
      description: 'Campaign volume by channel (WhatsApp, SMS, Email)',
      defaultPrompt: 'Break down campaign activity by channel. Compare send volumes, success rates, and scheduling patterns across WhatsApp, SMS and Email.',
    },
    {
      id: 'activity-trends',
      label: 'Activity Trends',
      description: 'Recent broadcast activity and scheduling',
      defaultPrompt: 'Summarise recent marketing activity trends including broadcast frequency, scheduling patterns, and campaign status distribution.',
    },
  ];

  private readonly service = inject(MarketingService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const [campaigns, segments, templates] = await Promise.all([
      this.service.getCampaigns().catch(() => []),
      this.service.getSegments().catch(() => []),
      this.service.getTemplates().catch(() => []),
    ]);

    const statusMap: Record<string, number> = {};
    for (const c of campaigns) statusMap[c.status] = (statusMap[c.status] ?? 0) + 1;

    const channelMap: Record<string, number> = {};
    for (const c of campaigns) channelMap[c.channel] = (channelMap[c.channel] ?? 0) + 1;

    const totalSent = campaigns.reduce((s, c) => s + c.sentCount, 0);
    const totalFailed = campaigns.reduce((s, c) => s + c.failedCount, 0);
    const totalRecipients = campaigns.reduce((s, c) => s + c.totalCount, 0);

    return {
      campaigns: {
        total: campaigns.length,
        byStatus: statusMap,
        byChannel: channelMap,
        totalRecipients,
        totalSent,
        totalFailed,
        deliveryRate: totalRecipients === 0 ? 0 : Math.round((totalSent / totalRecipients) * 100),
        scheduled: campaigns.filter(c => c.scheduledAt !== null && c.status === 'Draft').length,
      },
      audiences: {
        totalSegments: segments.length,
        totalMembers: segments.reduce((s, seg) => s + seg.memberCount, 0),
        largestSegment: segments.sort((a, b) => b.memberCount - a.memberCount)[0]?.name ?? null,
      },
      templates: {
        total: templates.length,
        active: templates.filter(t => t.isActive).length,
        byChannel: templates.reduce((acc: Record<string, number>, t) => {
          acc[t.channel] = (acc[t.channel] ?? 0) + 1;
          return acc;
        }, {}),
      },
    };
  }
}
