import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { ContractsService } from './contracts.service';

@Injectable()
export class ContractsReportProvider implements AiReportProvider {
  readonly moduleId = 'contracts';
  readonly moduleLabel = 'Contracts';

  readonly templates: ReportTemplate[] = [
    {
      id: 'contract-portfolio',
      label: 'Contract Portfolio',
      description: 'Overview of total portfolio value and status distribution',
      defaultPrompt: 'Summarise the contract portfolio. What is the total value, how is it split by status, and what is the overall health of the portfolio?',
    },
    {
      id: 'expiry-renewal',
      label: 'Expiry & Renewal',
      description: 'Contracts expiring soon and renewal actions needed',
      defaultPrompt: 'Analyse expiring contracts. Which contracts are at risk in the next 30 and 90 days? What is the combined value at risk and what renewal actions are needed?',
    },
    {
      id: 'template-analysis',
      label: 'Template Analysis',
      description: 'Contract template usage and coverage',
      defaultPrompt: 'Analyse contract template usage. Which templates are most used? Are there gaps in template coverage for common contract types?',
    },
    {
      id: 'contract-value-trends',
      label: 'Contract Value Trends',
      description: 'Monthly new contract volume and value trends',
      defaultPrompt: 'Analyse contract creation trends over the last 6 months. Is the volume growing or declining? What is the average value per contract this period?',
    },
    {
      id: 'compliance-overview',
      label: 'Compliance Overview',
      description: 'Signature status and contract compliance health',
      defaultPrompt: 'Review contract compliance. How many active contracts are fully signed? Are there unsigned or expired contracts creating compliance risk?',
    },
  ];

  private readonly svc = inject(ContractsService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const contracts = await this.svc.getAll().catch(() => []);

    const today = new Date(); today.setHours(0, 0, 0, 0);
    const in30 = new Date(today); in30.setDate(in30.getDate() + 30);
    const in90 = new Date(today); in90.setDate(in90.getDate() + 90);

    const active = contracts.filter((c) => c.status === 'Active');
    const totalValue = contracts.reduce((s, c) => s + c.value, 0);
    const activeValue = active.reduce((s, c) => s + c.value, 0);

    const expiringSoon = active.filter((c) => {
      if (!c.endDate) return false;
      const d = new Date(c.endDate);
      return d >= today && d <= in30;
    });

    const expiringIn90 = active.filter((c) => {
      if (!c.endDate) return false;
      const d = new Date(c.endDate);
      return d >= today && d <= in90;
    });

    const statusMap = new Map<string, { count: number; value: number }>();
    for (const c of contracts) {
      const e = statusMap.get(c.status) ?? { count: 0, value: 0 };
      e.count++;
      e.value += c.value;
      statusMap.set(c.status, e);
    }

    return {
      total: contracts.length,
      totalValue: Math.round(totalValue),
      activeValue: Math.round(activeValue),
      avgValue: contracts.length === 0 ? 0 : Math.round(totalValue / contracts.length),
      expiringSoon: expiringSoon.length,
      expiringSoonValue: Math.round(expiringSoon.reduce((s, c) => s + c.value, 0)),
      expiringIn90: expiringIn90.length,
      expiringIn90Value: Math.round(expiringIn90.reduce((s, c) => s + c.value, 0)),
      statusBreakdown: [...statusMap.entries()].map(([status, d]) => ({
        status, count: d.count, value: Math.round(d.value),
      })),
      renewalPipeline: expiringIn90.slice(0, 10).map((c) => ({
        title: c.title, party: c.partyName, endDate: c.endDate, value: c.value,
      })),
    };
  }
}
