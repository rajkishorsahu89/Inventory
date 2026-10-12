import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { SalesService, SalesOrder } from './sales.service';

@Component({
  selector: 'app-sales-dashboard',
  standalone: true,
  imports: [DecimalPipe, PageHeaderComponent, StatCardComponent, CardComponent, BadgeComponent, IconComponent, SkeletonComponent],
  templateUrl: './sales-dashboard.component.html',
})
export class SalesDashboardComponent implements OnInit {
  private readonly service = inject(SalesService);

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

  async ngOnInit() {
    this.loading.set(true);
    try { this.orders.set(await this.service.getOrders()); } finally { this.loading.set(false); }
  }

  statusTone(status: string): BadgeTone {
    const map: Record<string, BadgeTone> = { Draft: 'neutral', Confirmed: 'primary', Fulfilled: 'success', Cancelled: 'danger' };
    return map[status] ?? 'neutral';
  }
}
