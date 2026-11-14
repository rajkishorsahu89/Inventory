import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { SalesService, SalesOrder, CustomerInvoice, SalesQuotation } from './sales.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

/** null = All time; 0 = Today only; positive = last N days */
type Period = null | 0 | 7 | 30 | 90 | 180 | 365;

function monthLabel(isoMonth: string): string {
  const [y, m] = isoMonth.split('-');
  return `${new Date(2000, +m - 1).toLocaleString('default', { month: 'short' })} '${y.slice(2)}`;
}

@Component({
  selector: 'app-sales-reports',
  standalone: true,
  imports: [DecimalPipe, BaseChartDirective, AiReportPanelComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent, OrgCurrencyPipe],
  templateUrl: './sales-reports.component.html',
})
export class SalesReportsComponent implements OnInit {
  private readonly service = inject(SalesService);
  protected readonly aiFeature = inject(AiFeatureService);

  orders = signal<SalesOrder[]>([]);
  invoices = signal<CustomerInvoice[]>([]);
  quotations = signal<SalesQuotation[]>([]);
  loading = signal(true);
  activeTab = signal<'revenue' | 'customers' | 'products'>('revenue');
  showAiPanel = signal(false);
  period = signal<Period>(180);

  readonly periods: { label: string; value: Period }[] = [
    { label: 'Today', value: 0 },
    { label: '7D', value: 7 },
    { label: '1M', value: 30 },
    { label: '3M', value: 90 },
    { label: '6M', value: 180 },
    { label: '1Y', value: 365 },
    { label: 'All', value: null },
  ];

  // ── Filtered by period ─────────────────────────────────────────────────
  private readonly cutoffStr = computed(() => {
    const days = this.period();
    if (days === null) return '';                 // All time
    const d = new Date();
    if (days === 0) return d.toISOString().slice(0, 10);  // Today only
    d.setDate(d.getDate() - days);
    return d.toISOString().slice(0, 10);
  });

  private filteredOrders = computed(() => {
    const c = this.cutoffStr();
    return c ? this.orders().filter(o => o.orderDate >= c) : this.orders();
  });

  private filteredInvoices = computed(() => {
    const c = this.cutoffStr();
    return c ? this.invoices().filter(i => i.invoiceDate >= c) : this.invoices();
  });

  // ── Revenue stats ──────────────────────────────────────────────────────
  totalRevenue = computed(() =>
    this.filteredInvoices().filter(i => i.status === 'Paid').reduce((s, i) => s + i.totalAmount, 0)
  );
  totalInvoiced = computed(() =>
    this.filteredInvoices().reduce((s, i) => s + i.totalAmount, 0)
  );
  outstanding = computed(() =>
    this.filteredInvoices().reduce((s, i) => s + (i.totalAmount - i.amountPaid), 0)
  );
  totalOrders = computed(() => this.filteredOrders().length);
  fulfilledOrders = computed(() =>
    this.filteredOrders().filter(o => o.status === 'Fulfilled').length
  );
  avgOrderValue = computed(() => {
    const orders = this.filteredOrders();
    if (!orders.length) return 0;
    const total = orders.reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.qty * l.unitPrice, 0), 0);
    return total / orders.length;
  });
  collectionRate = computed(() => {
    const invoiced = this.totalInvoiced();
    if (!invoiced) return 0;
    const paid = this.filteredInvoices().reduce((s, i) => s + i.amountPaid, 0);
    return Math.round(paid / invoiced * 100);
  });
  taxCollected = computed(() =>
    this.filteredInvoices().reduce((s, i) => s + (i.taxAmount ?? 0), 0)
  );

  momGrowthPct = computed<number | null>(() => {
    const now = new Date();
    const thisM = now.getMonth(), thisY = now.getFullYear();
    const lastM = thisM === 0 ? 11 : thisM - 1;
    const lastY = thisM === 0 ? thisY - 1 : thisY;
    const curr = this.invoices()
      .filter(i => { const d = new Date(i.invoiceDate); return d.getFullYear() === thisY && d.getMonth() === thisM; })
      .reduce((s, i) => s + i.totalAmount, 0);
    const prev = this.invoices()
      .filter(i => { const d = new Date(i.invoiceDate); return d.getFullYear() === lastY && d.getMonth() === lastM; })
      .reduce((s, i) => s + i.totalAmount, 0);
    if (!prev) return null;
    return Math.round((curr - prev) / prev * 100);
  });

  // ── Invoice aging ──────────────────────────────────────────────────────
  overdueInvoices = computed(() => {
    const today = new Date().toISOString().slice(0, 10);
    return this.filteredInvoices().filter(i => i.status !== 'Paid' && i.dueDate && i.dueDate < today);
  });

  agingBuckets = computed(() => {
    const today = new Date();
    const buckets = [
      { label: '1–30 days', count: 0, amount: 0 },
      { label: '31–60 days', count: 0, amount: 0 },
      { label: '61–90 days', count: 0, amount: 0 },
      { label: '90+ days', count: 0, amount: 0 },
    ];
    for (const inv of this.overdueInvoices()) {
      const days = Math.floor((today.getTime() - new Date(inv.dueDate!).getTime()) / 86400000);
      const remaining = inv.totalAmount - inv.amountPaid;
      const idx = days <= 30 ? 0 : days <= 60 ? 1 : days <= 90 ? 2 : 3;
      buckets[idx].count++;
      buckets[idx].amount += remaining;
    }
    return buckets.filter(b => b.count > 0);
  });

  maxAgingAmount = computed(() => Math.max(...this.agingBuckets().map(b => b.amount), 1));

  // ── Order status breakdown ─────────────────────────────────────────────
  statusCounts = computed(() => {
    const statusColors: Record<string, string> = {
      Draft: '#94a3b8', Confirmed: '#4f46e5', Fulfilled: '#16a34a', Cancelled: '#ef4444',
    };
    const total = this.filteredOrders().length || 1;
    return ['Draft', 'Confirmed', 'Fulfilled', 'Cancelled']
      .map(s => ({
        status: s,
        color: statusColors[s],
        count: this.filteredOrders().filter(o => o.status === s).length,
        pct: Math.round(this.filteredOrders().filter(o => o.status === s).length / total * 100),
      }))
      .filter(s => s.count > 0);
  });

  // ── Monthly bar chart (all-time, last 8 months) ────────────────────────
  monthlyChartData = computed<ChartData<'bar'>>(() => {
    const paidMap = new Map<string, number>();
    const outstandingMap = new Map<string, number>();
    for (const inv of this.invoices()) {
      const key = inv.invoiceDate.slice(0, 7);
      paidMap.set(key, (paidMap.get(key) ?? 0) + inv.amountPaid);
      outstandingMap.set(key, (outstandingMap.get(key) ?? 0) + (inv.totalAmount - inv.amountPaid));
    }
    const months = [...new Set([...paidMap.keys(), ...outstandingMap.keys()])].sort().slice(-8);
    return {
      labels: months.map(monthLabel),
      datasets: [
        { label: 'Collected', data: months.map(m => paidMap.get(m) ?? 0), backgroundColor: '#16a34a', borderRadius: 3, maxBarThickness: 36, stack: 'a' },
        { label: 'Outstanding', data: months.map(m => outstandingMap.get(m) ?? 0), backgroundColor: '#d97706', borderRadius: 3, maxBarThickness: 36, stack: 'a' },
      ],
    };
  });

  readonly monthlyChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'top', align: 'end', labels: { boxWidth: 10, padding: 14, font: { size: 11 } } },
      tooltip: {
        callbacks: {
          label: (ctx) => ` ${ctx.dataset.label}: ${new Intl.NumberFormat('en-IN', { maximumFractionDigits: 0 }).format(Number(ctx.parsed.y))}`,
        },
      },
    },
    scales: {
      x: { stacked: true, grid: { display: false }, ticks: { font: { size: 11 } } },
      y: { stacked: true, ticks: { callback: (v) => `${(Number(v) / 1000).toFixed(0)}k`, font: { size: 11 } }, grid: { color: 'rgba(148,152,176,0.12)' } },
    },
  };

  // ── Customer stats ─────────────────────────────────────────────────────
  uniqueCustomers = computed(() => new Set(this.filteredOrders().map(o => o.customerName)).size);
  repeatCustomers = computed(() => {
    const counts = new Map<string, number>();
    for (const o of this.filteredOrders()) counts.set(o.customerName, (counts.get(o.customerName) ?? 0) + 1);
    return [...counts.values()].filter(c => c > 1).length;
  });
  avgRevenuePerCustomer = computed(() => {
    const c = this.uniqueCustomers();
    return c ? this.totalInvoiced() / c : 0;
  });

  topCustomers = computed(() => {
    const map = new Map<string, { name: string; revenue: number; orders: number }>();
    const grandTotal = this.filteredOrders().reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.qty * l.unitPrice, 0), 0);
    for (const o of this.filteredOrders()) {
      const orderTotal = o.lines.reduce((s, l) => s + l.qty * l.unitPrice, 0);
      const e = map.get(o.customerName) ?? { name: o.customerName, revenue: 0, orders: 0 };
      e.revenue += orderTotal;
      e.orders++;
      map.set(o.customerName, e);
    }
    return [...map.values()]
      .sort((a, b) => b.revenue - a.revenue)
      .slice(0, 10)
      .map(c => ({ ...c, share: grandTotal ? Math.round(c.revenue / grandTotal * 100) : 0 }));
  });

  maxCustomerRevenue = computed(() => Math.max(...this.topCustomers().map(c => c.revenue), 1));

  quotationFunnel = computed(() => {
    const all = this.quotations();
    const draft = all.filter(q => q.status === 'Draft').length;
    const sent = all.filter(q => q.status === 'Sent').length;
    const accepted = all.filter(q => q.status === 'Accepted').length;
    const rejected = all.filter(q => q.status === 'Rejected').length;
    const convRate = all.length ? Math.round(accepted / all.length * 100) : 0;
    return { total: all.length, draft, sent, accepted, rejected, convRate };
  });

  // ── Product stats ──────────────────────────────────────────────────────
  topProducts = computed(() => {
    const map = new Map<string, { name: string; qty: number; revenue: number }>();
    const grandTotal = this.filteredOrders().reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.qty * l.unitPrice, 0), 0);
    for (const o of this.filteredOrders()) {
      for (const l of o.lines) {
        const e = map.get(l.productName) ?? { name: l.productName, qty: 0, revenue: 0 };
        e.qty += l.qty;
        e.revenue += l.qty * l.unitPrice;
        map.set(l.productName, e);
      }
    }
    return [...map.values()]
      .sort((a, b) => b.revenue - a.revenue)
      .slice(0, 10)
      .map(p => ({ ...p, avgPrice: p.qty ? p.revenue / p.qty : 0, share: grandTotal ? Math.round(p.revenue / grandTotal * 100) : 0 }));
  });

  maxProductRevenue = computed(() => Math.max(...this.topProducts().map(p => p.revenue), 1));
  totalUnitsSold = computed(() =>
    this.filteredOrders().reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.qty, 0), 0)
  );
  uniqueProductsSold = computed(() =>
    new Set(this.filteredOrders().flatMap(o => o.lines.map(l => l.productName))).size
  );
  avgUnitPrice = computed(() => {
    const units = this.totalUnitsSold();
    if (!units) return 0;
    return this.filteredOrders().reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.qty * l.unitPrice, 0), 0) / units;
  });

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [orders, invoices, quotations] = await Promise.all([
        this.service.getOrders(),
        this.service.getInvoices(),
        this.service.getQuotations(),
      ]);
      this.orders.set(orders);
      this.invoices.set(invoices);
      this.quotations.set(quotations);
    } finally { this.loading.set(false); }
  }
}
