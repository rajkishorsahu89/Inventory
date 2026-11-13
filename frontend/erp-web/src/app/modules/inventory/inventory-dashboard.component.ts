import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { InventoryService, StockItem, WarehouseSummary } from './inventory.service';

@Component({
  selector: 'app-inventory-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, OrgCurrencyPipe,
  ],
  templateUrl: './inventory-dashboard.component.html',
})
export class InventoryDashboardComponent implements OnInit {
  private readonly svc = inject(InventoryService);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  items = signal<StockItem[]>([]);

  readonly totalItems = computed(() => this.items().length);
  readonly totalValue = computed(() => this.items().reduce((s, i) => s + i.totalValue, 0));
  readonly lowStockCount = computed(() => this.items().filter(i => i.status === 'LowStock').length);
  readonly outOfStockCount = computed(() => this.items().filter(i => i.status === 'OutOfStock').length);

  readonly warehouses = computed<WarehouseSummary[]>(() => {
    const map = new Map<string, WarehouseSummary>();
    for (const item of this.items()) {
      const key = item.warehouse || 'No Warehouse';
      const e = map.get(key) ?? { warehouse: key, totalItems: 0, totalValue: 0, lowStockItems: 0, outOfStockItems: 0 };
      e.totalItems += 1;
      e.totalValue += item.totalValue;
      if (item.status === 'LowStock') e.lowStockItems += 1;
      if (item.status === 'OutOfStock') e.outOfStockItems += 1;
      map.set(key, e);
    }
    return [...map.values()].sort((a, b) => b.totalValue - a.totalValue);
  });

  readonly totalWarehouses = computed(() => this.warehouses().length);

  readonly lowStockItems = computed(() =>
    this.items()
      .filter(i => i.status === 'LowStock' || i.status === 'OutOfStock')
      .sort((a, b) => a.currentQty - b.currentQty)
      .slice(0, 10),
  );

  readonly categoryBreakdown = computed(() => {
    const map = new Map<string, { count: number; value: number }>();
    for (const item of this.items()) {
      const e = map.get(item.category) ?? { count: 0, value: 0 };
      map.set(item.category, { count: e.count + 1, value: e.value + item.totalValue });
    }
    return [...map.entries()]
      .map(([category, d]) => ({ category, ...d }))
      .sort((a, b) => b.value - a.value)
      .slice(0, 8);
  });

  readonly maxCategoryValue = computed(() =>
    Math.max(...this.categoryBreakdown().map(c => c.value), 1),
  );

  readonly maxReorderGap = computed(() =>
    Math.max(...this.lowStockItems().map(i => i.reorderPoint - i.currentQty), 1),
  );

  readonly Math = Math;

  statusTone(status: string): BadgeTone {
    if (status === 'InStock') return 'success';
    if (status === 'LowStock') return 'warning';
    if (status === 'OutOfStock') return 'danger';
    return 'neutral';
  }

  async ngOnInit(): Promise<void> {
    try {
      this.items.set(await this.svc.getItems());
    } finally {
      this.loading.set(false);
    }
  }
}
