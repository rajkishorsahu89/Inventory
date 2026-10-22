import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { SalesService, SalesOrder, CustomerInvoice } from './sales.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
@Component({
  selector: 'app-sales-reports',
  standalone: true,
  imports: [DecimalPipe, AiReportPanelComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent, OrgCurrencyPipe],
  templateUrl: './sales-reports.component.html',
})
export class SalesReportsComponent implements OnInit {
  private readonly service = inject(SalesService);
  protected readonly aiFeature = inject(AiFeatureService);

  orders = signal<SalesOrder[]>([]);
  invoices = signal<CustomerInvoice[]>([]);
  loading = signal(true);
  activeTab = signal<'revenue' | 'customers' | 'products'>('revenue');
  showAiPanel = signal(false);

  // --- revenue summary ---
  totalRevenue = computed(() => this.invoices().filter(i => i.status === 'Paid').reduce((s, i) => s + i.totalAmount, 0));
  outstanding = computed(() => this.invoices().reduce((s, i) => s + (i.totalAmount - i.amountPaid), 0));
  totalOrders = computed(() => this.orders().length);
  fulfilledOrders = computed(() => this.orders().filter(o => o.status === 'Fulfilled').length);

  // --- monthly revenue ---
  monthlyRevenue = computed(() => {
    const map = new Map<string, number>();
    for (const i of this.invoices()) {
      const key = i.invoiceDate.slice(0, 7);
      map.set(key, (map.get(key) ?? 0) + i.totalAmount);
    }
    return [...map.entries()].sort((a, b) => a[0].localeCompare(b[0])).slice(-6);
  });

  maxMonthly = computed(() => Math.max(...this.monthlyRevenue().map(m => m[1]), 1));

  // --- top customers ---
  topCustomers = computed(() => {
    const map = new Map<string, { name: string; revenue: number; orders: number }>();
    for (const o of this.orders()) {
      const total = o.lines.reduce((s, l) => s + l.qty * l.unitPrice, 0);
      const e = map.get(o.customerName) ?? { name: o.customerName, revenue: 0, orders: 0 };
      e.revenue += total;
      e.orders++;
      map.set(o.customerName, e);
    }
    return [...map.values()].sort((a, b) => b.revenue - a.revenue).slice(0, 10);
  });

  maxCustomerRevenue = computed(() => Math.max(...this.topCustomers().map(c => c.revenue), 1));

  // --- top products by qty ---
  topProducts = computed(() => {
    const map = new Map<string, { name: string; qty: number; revenue: number }>();
    for (const o of this.orders()) {
      for (const l of o.lines) {
        const e = map.get(l.productName) ?? { name: l.productName, qty: 0, revenue: 0 };
        e.qty += l.qty;
        e.revenue += l.qty * l.unitPrice;
        map.set(l.productName, e);
      }
    }
    return [...map.values()].sort((a, b) => b.revenue - a.revenue).slice(0, 10);
  });

  maxProductRevenue = computed(() => Math.max(...this.topProducts().map(p => p.revenue), 1));

  // --- status breakdown ---
  statusCounts = computed(() => {
    const statuses = ['Draft', 'Confirmed', 'Fulfilled', 'Cancelled'];
    const total = this.orders().length || 1;
    return statuses.map(s => ({
      status: s,
      count: this.orders().filter(o => o.status === s).length,
      pct: Math.round(this.orders().filter(o => o.status === s).length / total * 100),
    })).filter(s => s.count > 0);
  });

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [orders, invoices] = await Promise.all([this.service.getOrders(), this.service.getInvoices()]);
      this.orders.set(orders);
      this.invoices.set(invoices);
    } finally { this.loading.set(false); }
  }
}
