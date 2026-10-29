import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { MaintenanceService } from './maintenance.service';

@Injectable()
export class MaintenanceReportProvider implements AiReportProvider {
  readonly moduleId = 'maintenance';
  readonly moduleLabel = 'Maintenance';

  readonly templates: ReportTemplate[] = [
    {
      id: 'work-order-overview',
      label: 'Work Order Overview',
      description: 'Status and priority breakdown of all work orders',
      defaultPrompt: 'Summarise the current work order status. How many are open, in progress, or overdue? Highlight critical priority items.',
    },
    {
      id: 'cost-analysis',
      label: 'Cost Analysis',
      description: 'Estimated vs actual maintenance cost performance',
      defaultPrompt: 'Analyse maintenance costs. Are we over or under budget? Which work orders drove the largest cost variances?',
    },
    {
      id: 'schedule-compliance',
      label: 'Schedule Compliance',
      description: 'Maintenance schedule adherence and overdue tasks',
      defaultPrompt: 'Evaluate maintenance schedule compliance. What is the compliance rate? Which schedules are overdue and what is the risk?',
    },
    {
      id: 'overdue-analysis',
      label: 'Overdue Analysis',
      description: 'Deep dive into overdue and at-risk work orders',
      defaultPrompt: 'Analyse all overdue work orders. Identify patterns by asset, priority, and assignee. Recommend prioritisation actions.',
    },
    {
      id: 'completion-trends',
      label: 'Completion Trends',
      description: 'Work order completion rates over recent months',
      defaultPrompt: 'Summarise work order completion trends over the last 6 months. Is throughput improving? What is the average time to completion?',
    },
  ];

  private readonly svc = inject(MaintenanceService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const [workOrders, schedules] = await Promise.all([
      this.svc.getWorkOrders().catch(() => []),
      this.svc.getSchedules().catch(() => []),
    ]);

    const today = new Date().toISOString().slice(0, 10);
    const overdue = workOrders.filter(
      (w) => w.status !== 'Completed' && w.status !== 'Cancelled' && w.dueDate.slice(0, 10) < today,
    );

    const priorityMap: Record<string, number> = {};
    for (const w of workOrders) priorityMap[w.priority] = (priorityMap[w.priority] ?? 0) + 1;

    const woWithActual = workOrders.filter((w) => w.actualCost !== null);
    const totalEstimated = woWithActual.reduce((s, w) => s + w.estimatedCost, 0);
    const totalActual = woWithActual.reduce((s, w) => s + (w.actualCost ?? 0), 0);

    const done = workOrders.filter((w) => w.status === 'Completed' && w.completedAt);
    const avgCompletionDays = done.length === 0 ? 0 : Math.round(
      done.reduce((sum, w) => {
        return sum + (new Date(w.completedAt!).getTime() - new Date(w.createdAt).getTime()) / (1000 * 60 * 60 * 24);
      }, 0) / done.length,
    );

    const activeSchedules = schedules.filter((s) => s.isActive);
    const overdueSchedules = activeSchedules.filter((s) => s.nextDueDate.slice(0, 10) < today);

    return {
      workOrders: {
        total: workOrders.length,
        open: workOrders.filter((w) => w.status === 'Open').length,
        inProgress: workOrders.filter((w) => w.status === 'InProgress').length,
        completed: workOrders.filter((w) => w.status === 'Completed').length,
        cancelled: workOrders.filter((w) => w.status === 'Cancelled').length,
        overdue: overdue.length,
        byPriority: priorityMap,
        avgCompletionDays,
      },
      costs: {
        workOrdersWithActualCost: woWithActual.length,
        totalEstimated,
        totalActual,
        variance: totalActual - totalEstimated,
        isOverBudget: totalActual > totalEstimated,
      },
      schedules: {
        total: schedules.length,
        active: activeSchedules.length,
        overdue: overdueSchedules.length,
        complianceRate: activeSchedules.length === 0 ? 100 :
          Math.round(((activeSchedules.length - overdueSchedules.length) / activeSchedules.length) * 100),
      },
    };
  }
}
