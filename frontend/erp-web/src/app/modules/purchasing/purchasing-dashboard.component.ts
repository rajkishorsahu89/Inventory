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
import { PurchasingService, PurchaseOrder } from './purchasing.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-purchasing-dashboard',
  standalone: true,
  imports: [DecimalPipe, BaseChartDirective, PageHeaderComponent, StatCardComponent, CardComponent, BadgeComponent, IconComponent, SkeletonComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-dashboard.component.html',
})
export class PurchasingDashboardComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  readonly orgCurrency = inject(OrgCurrencyService);

  orders = signal<PurchaseOrder[]>([]);
  loading = signal(true);

  totalSpend = computed(() =>
    this.orders().filter(o => o.status === 'Received')
      .reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.orderedQty * l.unitPrice, 0), 0));

  totalOrderValue = computed(() =>
    this.orders().reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.orderedQty * l.unitPrice, 0), 0));

  draftPOs = computed(() => this.orders().filter(o => o.status === 'Draft').length);
  pendingApproval = computed(() => this.orders().filter(o => o.status === 'Submitted').length);
  approvedPOs = computed(() => this.orders().filter(o => o.status === 'Approved').length);
  receivedPOs = computed(() => this.orders().filter(o => o.status === 'Received').length);
  cancelledPOs = computed(() => this.orders().filter(o => o.status === 'Cancelled').length);

  statusCounts = computed(() => {
    const map: Record<string, number> = {};
    for (const o of this.orders()) map[o.status] = (map[o.status] ?? 0) + 1;
    const total = this.orders().length || 1;
    return Object.entries(map).map(([status, count]) => ({ status, count, pct: Math.round((count / total) * 100) }))
      .sort((a, b) => b.count - a.count);
  });

  topSuppliers = computed(() => {
    const map = new Map<string, { name: string; count: number; spend: number }>();
    for (const o of this.orders()) {
      const cur = map.get(o.supplierId) ?? { name: o.supplierName, count: 0, spend: 0 };
      cur.count++;
      cur.spend += o.lines.reduce((s, l) => s + l.orderedQty * l.unitPrice, 0);
      map.set(o.supplierId, cur);
    }
    return [...map.values()].sort((a, b) => b.spend - a.spend).slice(0, 5);
  });

  recentOrders = computed(() =>
    [...this.orders()].sort((a, b) => new Date(b.orderDate).getTime() - new Date(a.orderDate).getTime()).slice(0, 8));

  // --- charts ---
  statusChartData = computed<ChartData<'doughnut'>>(() => {
    const colors: Record<string, string> = {
      Draft: '#94a3b8', Submitted: '#f59e0b', Approved: '#4f46e5', Received: '#16a34a', Cancelled: '#dc2626',
    };
    const counts = this.statusCounts();
    return {
      labels: counts.map(s => s.status),
      datasets: [{ data: counts.map(s => s.count), backgroundColor: counts.map(s => colors[s.status] ?? '#94a3b8'), borderWidth: 0, hoverOffset: 4 }],
    };
  });

  readonly statusChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '65%',
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, padding: 10, font: { size: 11 } } } },
  };

  monthlyChartData = computed<ChartData<'bar'>>(() => {
    const map = new Map<string, number>();
    for (const o of this.orders()) {
      const key = o.orderDate.slice(0, 7);
      map.set(key, (map.get(key) ?? 0) + o.lines.reduce((s, l) => s + l.orderedQty * l.unitPrice, 0));
    }
    const months = [...map.entries()].sort((a, b) => a[0].localeCompare(b[0])).slice(-6);
    return {
      labels: months.map(m => {
        const [y, mo] = m[0].split('-');
        return new Date(+y, +mo - 1).toLocaleString('en-IN', { month: 'short', year: '2-digit' });
      }),
      datasets: [{ label: `PO Value (${this.orgCurrency.symbol()})`, data: months.map(m => m[1]), backgroundColor: 'rgba(79,70,229,0.75)', borderRadius: 4 }],
    };
  });

  readonly monthlyChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false }, ticks: { font: { size: 10 } } },
      y: { grid: { color: 'rgba(128,128,128,0.1)' }, ticks: { font: { size: 10 } } },
    },
  };

  async ngOnInit() {
    this.loading.set(true);
    try { this.orders.set(await this.service.getOrders()); } finally { this.loading.set(false); }
  }

  statusTone(status: string): BadgeTone {
    const map: Record<string, BadgeTone> = { Draft: 'neutral', Submitted: 'warning', Approved: 'primary', Received: 'success', Cancelled: 'danger' };
    return map[status] ?? 'neutral';
  }

  orderTotal(o: PurchaseOrder): number { return o.lines.reduce((s, l) => s + l.orderedQty * l.unitPrice, 0); }
}
