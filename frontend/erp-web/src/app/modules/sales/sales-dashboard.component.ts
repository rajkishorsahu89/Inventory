import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { SalesService, SalesOrder } from './sales.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

const STATUS_COLORS: Record<string, string> = {
  Draft: '#9498b0',
  Confirmed: '#4f46e5',
  Fulfilled: '#16a34a',
  Cancelled: '#dc2626',
};

@Component({
  selector: 'app-sales-dashboard',
  standalone: true,
  imports: [DecimalPipe, BaseChartDirective, PageHeaderComponent, StatCardComponent, CardComponent, BadgeComponent, IconComponent, SkeletonComponent, OrgCurrencyPipe],
  templateUrl: './sales-dashboard.component.html',
})
export class SalesDashboardComponent implements OnInit {
  private readonly service = inject(SalesService);
  readonly orgCurrency = inject(OrgCurrencyService);

  orders = signal<SalesOrder[]>([]);
  loading = signal(true);

  orderTotal = (o: SalesOrder) => o.lines.reduce((s, l) => s + l.qty * l.unitPrice, 0);

  totalRevenue = computed(() =>
    this.orders().filter(o => o.status === 'Fulfilled').reduce((s, o) => s + this.orderTotal(o), 0));

  confirmedCount = computed(() => this.orders().filter(o => o.status === 'Confirmed').length);
  fulfilledCount = computed(() => this.orders().filter(o => o.status === 'Fulfilled').length);
  avgOrderValue = computed(() => {
    const fulfilled = this.orders().filter(o => o.status === 'Fulfilled');
    if (fulfilled.length === 0) return 0;
    return fulfilled.reduce((s, o) => s + this.orderTotal(o), 0) / fulfilled.length;
  });

  statusCounts = computed(() => {
    const map: Record<string, number> = {};
    for (const o of this.orders()) map[o.status] = (map[o.status] ?? 0) + 1;
    const total = this.orders().length || 1;
    return Object.entries(map).map(([status, count]) => ({ status, count, pct: Math.round((count / total) * 100) }))
      .sort((a, b) => b.count - a.count);
  });

  topProducts = computed(() => {
    const map = new Map<string, { name: string; qty: number; revenue: number }>();
    for (const o of this.orders()) {
      for (const l of o.lines) {
        const cur = map.get(l.productId) ?? { name: l.productName, qty: 0, revenue: 0 };
        cur.qty += l.qty;
        cur.revenue += l.qty * l.unitPrice;
        map.set(l.productId, cur);
      }
    }
    return [...map.values()].sort((a, b) => b.revenue - a.revenue).slice(0, 5);
  });

  recentOrders = computed(() =>
    [...this.orders()].sort((a, b) => new Date(b.orderDate).getTime() - new Date(a.orderDate).getTime()).slice(0, 8));

  revenueByMonthChartData = computed<ChartData<'bar'>>(() => {
    const now = new Date();
    const months: string[] = [];
    const values: number[] = [];
    for (let i = 5; i >= 0; i--) {
      const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
      months.push(d.toLocaleString('default', { month: 'short' }));
      const total = this.orders()
        .filter(o => {
          if (o.status !== 'Fulfilled') return false;
          const date = new Date(o.orderDate);
          return date.getFullYear() === d.getFullYear() && date.getMonth() === d.getMonth();
        })
        .reduce((s, o) => s + this.orderTotal(o), 0);
      values.push(total);
    }
    return { labels: months, datasets: [{ label: 'Revenue', data: values, backgroundColor: '#4f46e5', borderRadius: 6, maxBarThickness: 40 }] };
  });

  orderStatusChartData = computed<ChartData<'doughnut'>>(() => {
    const statuses = ['Draft', 'Confirmed', 'Fulfilled', 'Cancelled'];
    const labels: string[] = [];
    const data: number[] = [];
    const colors: string[] = [];
    for (const s of statuses) {
      const count = this.orders().filter(o => o.status === s).length;
      if (count > 0) { labels.push(s); data.push(count); colors.push(STATUS_COLORS[s] ?? '#9498b0'); }
    }
    return { labels, datasets: [{ data, backgroundColor: colors, borderWidth: 0, hoverOffset: 6 }] };
  });

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: { callbacks: { label: (ctx) => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN')}` } },
    },
    scales: {
      y: { ticks: { callback: (v) => `${this.orgCurrency.symbol()}${Number(v).toLocaleString('en-IN')}` }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  async ngOnInit() {
    this.loading.set(true);
    try { this.orders.set(await this.service.getOrders()); } finally { this.loading.set(false); }
  }

  statusTone(status: string): BadgeTone {
    const map: Record<string, BadgeTone> = { Draft: 'neutral', Confirmed: 'primary', Fulfilled: 'success', Cancelled: 'danger' };
    return map[status] ?? 'neutral';
  }
}
