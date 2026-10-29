import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { SubscriptionsService } from './subscriptions.service';

@Injectable()
export class SubscriptionsReportProvider implements AiReportProvider {
  readonly moduleId = 'subscriptions';
  readonly moduleLabel = 'Subscriptions';

  readonly templates: ReportTemplate[] = [
    {
      id: 'mrr-arr',
      label: 'MRR / ARR Health',
      description: 'Monthly and annual recurring revenue analysis',
      defaultPrompt: 'Analyse the current MRR and ARR. Is revenue growing or declining? Break down by billing cycle and identify concentration risks.',
    },
    {
      id: 'churn-analysis',
      label: 'Churn Analysis',
      description: 'Subscriber churn rate and at-risk accounts',
      defaultPrompt: 'Analyse subscriber churn. What is the overall churn rate? Which plans have the highest churn and what actions could reduce it?',
    },
    {
      id: 'plan-performance',
      label: 'Plan Performance',
      description: 'Revenue contribution and subscriber count per plan',
      defaultPrompt: 'Compare plan performance by subscriber count and ARR contribution. Which plan is the most profitable and which underperforms?',
    },
    {
      id: 'trial-conversion',
      label: 'Trial Conversion',
      description: 'Active trials and expiry pipeline',
      defaultPrompt: 'Analyse the trial pipeline. How many trials are active and expiring soon? What is the potential ARR if all trials convert?',
    },
    {
      id: 'growth-summary',
      label: 'Growth Summary',
      description: 'New subscriber growth vs churn trends',
      defaultPrompt: 'Summarise subscriber growth trends over the last 6 months. Is net growth positive? Identify the best and worst months.',
    },
  ];

  private readonly svc = inject(SubscriptionsService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const subs = await this.svc.getSubscriptions().catch(() => []);

    const active = subs.filter((s) => s.status === 'Active');
    const cancelled = subs.filter((s) => s.status === 'Cancelled');
    const trial = subs.filter((s) => s.status === 'Trial');

    const mrr = active
      .filter((s) => s.billingCycle === 'Monthly')
      .reduce((sum, s) => sum + s.price, 0);
    const arr = active.reduce((sum, s) => {
      if (s.billingCycle === 'Annual') return sum + s.price;
      if (s.billingCycle === 'Quarterly') return sum + s.price * 4;
      return sum + s.price * 12;
    }, 0);

    const planMap: Record<string, { count: number; arr: number }> = {};
    for (const s of active) {
      const entry = planMap[s.planName] ?? { count: 0, arr: 0 };
      entry.count++;
      entry.arr += s.billingCycle === 'Annual' ? s.price
        : s.billingCycle === 'Quarterly' ? s.price * 4 : s.price * 12;
      planMap[s.planName] = entry;
    }

    const cycleMap: Record<string, number> = {};
    for (const s of active) cycleMap[s.billingCycle] = (cycleMap[s.billingCycle] ?? 0) + 1;

    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() + 7);
    const expiringTrials = trial.filter((s) => s.trialEndsAt && new Date(s.trialEndsAt) <= cutoff);

    const now = new Date();
    const cutoff30 = new Date();
    cutoff30.setDate(cutoff30.getDate() - 30);
    const newThisMonth = subs.filter((s) => new Date(s.createdAt) >= cutoff30).length;
    const churnedThisMonth = cancelled.filter((s) => s.cancelledAt && new Date(s.cancelledAt) >= cutoff30).length;

    return {
      totals: { total: subs.length, active: active.length, trial: trial.length, cancelled: cancelled.length },
      revenue: { mrr, arr, avgArrPerSubscriber: active.length ? Math.round(arr / active.length) : 0 },
      churn: {
        overallChurnRate: Math.round((cancelled.length / (active.length + cancelled.length || 1)) * 100),
        churnedThisMonth,
      },
      growth: { newThisMonth, netThisMonth: newThisMonth - churnedThisMonth },
      plans: planMap,
      billingCycles: cycleMap,
      trials: { active: trial.length, expiringThisWeek: expiringTrials.length, potentialArr: expiringTrials.reduce((s, t) => s + (t.billingCycle === 'Annual' ? t.price : t.billingCycle === 'Quarterly' ? t.price * 4 : t.price * 12), 0) },
    };
  }
}
