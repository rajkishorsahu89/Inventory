import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InventoryService, Product } from './inventory.service';

@Component({
  selector: 'app-inventory-dashboard',
  standalone: true,
  imports: [DecimalPipe, RouterLink, PageHeaderComponent, StatCardComponent, CardComponent,
    BadgeComponent, SkeletonComponent, ButtonComponent, IconComponent],
  templateUrl: './inventory-dashboard.component.html',
})
export class InventoryDashboardComponent implements OnInit {
  private readonly service = inject(InventoryService);

  products = signal<Product[]>([]);
  loading = signal(true);

  totalProducts = computed(() => this.products().length);
  inStockCount = computed(() => this.products().filter(p => p.currentStock > p.reorderLevel).length);
  lowStockCount = computed(() => this.products().filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel).length);
  outOfStockCount = computed(() => this.products().filter(p => p.currentStock === 0).length);
  totalValue = computed(() => this.products().reduce((s, p) => s + p.currentStock * p.unitPrice, 0));

  categoryBreakdown = computed(() => {
    const map = new Map<string, { count: number; value: number; inStock: number }>();
    for (const p of this.products()) {
      const cat = p.category ?? 'Uncategorized';
      const e = map.get(cat) ?? { count: 0, value: 0, inStock: 0 };
      e.count++;
      e.value += p.currentStock * p.unitPrice;
      if (p.currentStock > p.reorderLevel) e.inStock++;
      map.set(cat, e);
    }
    return [...map.entries()]
      .map(([name, d]) => ({ name, ...d }))
      .sort((a, b) => b.value - a.value);
  });

  needsAttention = computed(() =>
    this.products()
      .filter(p => p.currentStock <= p.reorderLevel)
      .sort((a, b) => a.currentStock - b.currentStock)
      .slice(0, 10)
  );

  topValueProducts = computed(() =>
    [...this.products()]
      .map(p => ({ ...p, bookValue: p.currentStock * p.unitPrice }))
      .filter(p => p.bookValue > 0)
      .sort((a, b) => b.bookValue - a.bookValue)
      .slice(0, 8)
  );

  inStockValue = computed(() =>
    this.products().filter(p => p.currentStock > p.reorderLevel).reduce((s, p) => s + p.currentStock * p.unitPrice, 0)
  );

  atRiskValue = computed(() =>
    this.products().filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel).reduce((s, p) => s + p.currentStock * p.unitPrice, 0)
  );

  stockTone(p: Product): BadgeTone {
    if (p.currentStock === 0) return 'danger';
    if (p.currentStock <= p.reorderLevel) return 'warning';
    return 'success';
  }

  stockLabel(p: Product): string {
    if (p.currentStock === 0) return 'Out of stock';
    return `Low (${p.currentStock} left)`;
  }

  async ngOnInit() {
    this.loading.set(true);
    try { this.products.set(await this.service.getAll()); } finally { this.loading.set(false); }
  }
}
