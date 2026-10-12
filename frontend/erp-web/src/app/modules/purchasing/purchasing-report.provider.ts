import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { PurchasingService } from './purchasing.service';

@Injectable()
export class PurchasingReportProvider implements AiReportProvider {
  readonly moduleId = 'purchasing';
  readonly moduleLabel = 'Purchasing';

  readonly templates: ReportTemplate[] = [
    {
      id: 'spend-overview',
      label: 'Spend Overview',
      description: 'Total purchasing spend and supplier breakdown',
      defaultPrompt: 'Analyse purchasing spend across all suppliers. Identify top suppliers by spend and highlight cost-saving opportunities.',
    },
    {
      id: 'po-status',
      label: 'PO Status Summary',
      description: 'Purchase order pipeline and approval rates',
      defaultPrompt: 'Summarise the current purchase order status distribution. Flag overdue approvals and bottlenecks in the PO workflow.',
    },
    {
      id: 'supplier-performance',
      label: 'Supplier Performance',
      description: 'Delivery and order fulfillment by supplier',
      defaultPrompt: 'Analyse supplier order volumes and identify which suppliers have the most completed vs pending POs.',
    },
  ];

  private readonly service = inject(PurchasingService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const [orders, suppliers] = await Promise.all([
      this.service.getOrders().catch(() => []),
      this.service.getSuppliers().catch(() => []),
    ]);

    const statusMap: Record<string, number> = {};
    for (const o of orders) statusMap[o.status] = (statusMap[o.status] ?? 0) + 1;

    const supplierSpend: Record<string, number> = {};
    for (const o of orders) {
      const spend = o.lines.reduce((s, l) => s + l.orderedQty * l.unitPrice, 0);
      supplierSpend[o.supplierName] = (supplierSpend[o.supplierName] ?? 0) + spend;
    }

    const totalSpend = orders.filter(o => o.status === 'Received')
      .reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.orderedQty * l.unitPrice, 0), 0);

    return {
      summary: {
        totalOrders: orders.length,
        totalSuppliers: suppliers.length,
        totalReceivedSpend: totalSpend,
        byStatus: statusMap,
      },
      topSuppliersBySpend: Object.entries(supplierSpend)
        .sort((a, b) => b[1] - a[1]).slice(0, 10)
        .map(([name, spend]) => ({ name, spend })),
    };
  }
}
