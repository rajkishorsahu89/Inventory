import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { SalesService } from './sales.service';

@Injectable()
export class SalesReportProvider implements AiReportProvider {
  readonly moduleId = 'sales';
  readonly moduleLabel = 'Sales';

  readonly templates: ReportTemplate[] = [
    {
      id: 'revenue-overview',
      label: 'Revenue Overview',
      description: 'Fulfilled revenue and order volume analysis',
      defaultPrompt: 'Analyse sales revenue from fulfilled orders. Identify revenue trends, top products, and growth opportunities.',
    },
    {
      id: 'order-pipeline',
      label: 'Order Pipeline',
      description: 'Sales order status and conversion funnel',
      defaultPrompt: 'Summarise the current sales order pipeline. Highlight conversion from draft to fulfilled and identify stalled orders.',
    },
    {
      id: 'customer-analysis',
      label: 'Customer Analysis',
      description: 'Top customers by order value',
      defaultPrompt: 'Analyse sales by customer. Identify top customers by revenue, frequency, and average order value.',
    },
    {
      id: 'product-performance',
      label: 'Product Performance',
      description: 'Best-selling products and revenue contribution',
      defaultPrompt: 'Identify the top-selling products by quantity and revenue. Highlight underperforming items.',
    },
  ];

  private readonly service = inject(SalesService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const orders = await this.service.getOrders().catch(() => []);

    const statusMap: Record<string, number> = {};
    for (const o of orders) statusMap[o.status] = (statusMap[o.status] ?? 0) + 1;

    const productRevenue: Record<string, { qty: number; revenue: number }> = {};
    for (const o of orders) {
      for (const l of o.lines) {
        const cur = productRevenue[l.productName] ?? { qty: 0, revenue: 0 };
        cur.qty += l.qty;
        cur.revenue += l.qty * l.unitPrice;
        productRevenue[l.productName] = cur;
      }
    }

    const customerRevenue: Record<string, number> = {};
    for (const o of orders) {
      const rev = o.lines.reduce((s, l) => s + l.qty * l.unitPrice, 0);
      customerRevenue[o.customerName] = (customerRevenue[o.customerName] ?? 0) + rev;
    }

    const fulfilledRevenue = orders.filter(o => o.status === 'Fulfilled')
      .reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.qty * l.unitPrice, 0), 0);

    return {
      summary: {
        totalOrders: orders.length,
        fulfilledRevenue,
        byStatus: statusMap,
      },
      topProductsByRevenue: Object.entries(productRevenue)
        .sort((a, b) => b[1].revenue - a[1].revenue).slice(0, 10)
        .map(([name, v]) => ({ name, ...v })),
      topCustomersByRevenue: Object.entries(customerRevenue)
        .sort((a, b) => b[1] - a[1]).slice(0, 10)
        .map(([name, revenue]) => ({ name, revenue })),
    };
  }
}
