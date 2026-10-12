import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { PurchasingService, PurchaseOrder } from './purchasing.service';

@Component({
  selector: 'app-purchasing-dashboard',
  standalone: true,
  imports: [DecimalPipe, PageHeaderComponent, StatCardComponent, CardComponent, BadgeComponent, IconComponent, SkeletonComponent],
  templateUrl: './purchasing-dashboard.component.html',
})
export class PurchasingDashboardComponent implements OnInit {
  private readonly service = inject(PurchasingService);

  orders = signal<PurchaseOrder[]>([]);
  loading = signal(true);

  totalSpend = computed(() =>
    this.orders().filter(o => o.status === 'Received')
      .reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.orderedQty * l.unitPrice, 0), 0));

  pendingApproval = computed(() => this.orders().filter(o => o.status === 'Submitted').length);
  approvedPOs = computed(() => this.orders().filter(o => o.status === 'Approved').length);
  receivedPOs = computed(() => this.orders().filter(o => o.status === 'Received').length);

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
