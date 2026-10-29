import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { ProductionService } from './production.service';

@Injectable()
export class ProductionReportProvider implements AiReportProvider {
  readonly moduleId = 'production';
  readonly moduleLabel = 'Manufacturing';

  readonly templates: ReportTemplate[] = [
    {
      id: 'efficiency-overview',
      label: 'Efficiency Overview',
      description: 'Work order completion rates and output efficiency',
      defaultPrompt: 'Analyse production efficiency. What is the overall completion rate, average output efficiency, and on-time delivery rate? Identify bottlenecks.',
    },
    {
      id: 'output-analysis',
      label: 'Output Analysis',
      description: 'Planned vs actual output by product',
      defaultPrompt: 'Compare planned vs actual production output across products. Which products consistently underperform and what might be causing the variance?',
    },
    {
      id: 'oee-assessment',
      label: 'OEE Assessment',
      description: 'Overall Equipment Effectiveness approximation',
      defaultPrompt: 'Assess the Overall Equipment Effectiveness (OEE). Based on availability, performance and quality metrics, where are the biggest losses?',
    },
    {
      id: 'cost-analysis',
      label: 'Production Cost Analysis',
      description: 'Labour and material cost breakdown',
      defaultPrompt: 'Analyse production costs. What is the split between labour and material costs? Which products or work orders are most expensive to produce?',
    },
    {
      id: 'backlog-review',
      label: 'Backlog Review',
      description: 'In-progress and planned work orders status',
      defaultPrompt: 'Review the current production backlog. How many work orders are in progress or planned? Are any at risk of missing their planned end dates?',
    },
  ];

  private readonly productionService = inject(ProductionService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const workOrders = await this.productionService.getWorkOrders().catch(() => []);

    const completed = workOrders.filter((w) => w.status === 'Completed');
    const inProgress = workOrders.filter((w) => w.status === 'InProgress');
    const planned = workOrders.filter((w) => w.status === 'Planned' || w.status === 'Draft');
    const nonDraft = workOrders.filter((w) => w.status !== 'Draft');

    const today = new Date().toISOString().slice(0, 10);
    const overdueInProgress = inProgress.filter((w) => w.plannedEndDate < today);

    const efficiencyRows = completed
      .filter((w) => w.actualQty != null && w.plannedQty > 0)
      .map((w) => ({
        efficiency: Math.round((w.actualQty! / w.plannedQty) * 100),
        onTime: w.actualCompletionDate != null && w.actualCompletionDate <= w.plannedEndDate,
      }));

    const avgEfficiency = efficiencyRows.length === 0 ? 0 :
      Math.round(efficiencyRows.reduce((s, r) => s + r.efficiency, 0) / efficiencyRows.length);
    const onTimeRate = efficiencyRows.length === 0 ? 0 :
      Math.round((efficiencyRows.filter((r) => r.onTime).length / efficiencyRows.length) * 100);
    const completionRate = nonDraft.length === 0 ? 0 :
      Math.round((completed.length / nonDraft.length) * 100);

    // OEE approximation: Performance × Quality (no downtime data, so Availability = 100%)
    const oee = Math.round((onTimeRate / 100) * (avgEfficiency / 100) * 100);

    const productMap = new Map<string, { planned: number; actual: number; labour: number; material: number; count: number }>();
    for (const w of completed) {
      const e = productMap.get(w.productName) ?? { planned: 0, actual: 0, labour: 0, material: 0, count: 0 };
      e.planned += w.plannedQty;
      e.actual += w.actualQty ?? 0;
      e.labour += w.labourCost;
      e.material += w.materialCost;
      e.count++;
      productMap.set(w.productName, e);
    }

    return {
      summary: {
        total: workOrders.length,
        completed: completed.length,
        inProgress: inProgress.length,
        planned: planned.length,
        completionRate,
        overdueInProgress: overdueInProgress.length,
      },
      efficiency: { avgEfficiency, onTimeRate, oee },
      costs: {
        totalLabour: Math.round(workOrders.reduce((s, w) => s + w.labourCost, 0)),
        totalMaterial: Math.round(workOrders.reduce((s, w) => s + w.materialCost, 0)),
      },
      topProducts: [...productMap.entries()]
        .sort((a, b) => b[1].actual - a[1].actual)
        .slice(0, 5)
        .map(([product, d]) => ({
          product,
          actual: d.actual,
          planned: d.planned,
          efficiency: d.planned === 0 ? 0 : Math.round((d.actual / d.planned) * 100),
        })),
    };
  }
}
