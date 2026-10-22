import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { Router } from '@angular/router';
import { DecimalPipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { CardComponent } from '../../shared/components/card.component';
import { InventoryService, Product, StockMovement } from './inventory.service';
import { PurchasingService, Supplier } from '../purchasing/purchasing.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
@Component({
  selector: 'app-inventory-reorder',
  standalone: true,
  imports: [DecimalPipe, PageHeaderComponent, StatCardComponent, ButtonComponent,
    BadgeComponent, SkeletonComponent, IconComponent, CardComponent, OrgCurrencyPipe],
  templateUrl: './inventory-reorder.component.html',
})
export class InventoryReorderComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly purchasingService = inject(PurchasingService);
  private readonly router = inject(Router);

  products = signal<Product[]>([]);
  suppliers = signal<Supplier[]>([]);
  loading = signal(true);
  movementsMap = signal<Map<string, StockMovement[]>>(new Map());

  outOfStock = computed(() => this.products().filter(p => p.currentStock === 0));
  lowStock = computed(() => this.products().filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel));
  needsReorder = computed(() =>
    [...this.outOfStock(), ...this.lowStock()].sort((a, b) => a.currentStock - b.currentStock)
  );

  totalRestockCost = computed(() =>
    this.needsReorder().reduce((s, p) => s + this.shortfall(p) * p.unitPrice, 0)
  );

  shortfall(p: Product): number {
    return Math.max(p.reorderLevel * 2 - p.currentStock, p.reorderLevel);
  }

  stockFillPct(p: Product): number {
    if (p.reorderLevel <= 0) return p.currentStock > 0 ? 100 : 0;
    return Math.min(Math.round(p.currentStock / p.reorderLevel * 100), 100);
  }

  urgencyLabel(p: Product): string {
    if (p.currentStock === 0) return 'Urgent';
    const pct = this.stockFillPct(p);
    return pct <= 25 ? 'Critical' : 'Low';
  }

  stockTone(p: Product): BadgeTone {
    if (p.currentStock === 0) return 'danger';
    return 'warning';
  }

  stockLabel(p: Product): string {
    if (p.currentStock === 0) return 'Out of stock';
    return `Low: ${p.currentStock} / ${p.reorderLevel}`;
  }

  async ngOnInit() {
    this.loading.set(true);
    const [products, suppliers] = await Promise.all([
      this.inventoryService.getAll(),
      this.purchasingService.getSuppliers(),
    ]);
    this.products.set(products.filter(p => p.isActive));
    this.suppliers.set(suppliers);
    const ids = products.filter(p => p.isActive && p.currentStock <= p.reorderLevel).map(p => p.id);
    const results = await Promise.all(ids.map(id => this.inventoryService.getMovements(id).catch(() => [] as StockMovement[])));
    const map = new Map<string, StockMovement[]>();
    ids.forEach((id, i) => map.set(id, results[i]));
    this.movementsMap.set(map);
    this.loading.set(false);
  }

  daysUntilStockout(p: Product): number | null {
    if (p.currentStock === 0) return 0;
    const movements = this.movementsMap().get(p.id) ?? [];
    const cutoff = new Date(Date.now() - 30 * 86400_000);
    const totalOut = movements
      .filter(m => m.movementType === 'Out' && new Date(m.occurredAt) >= cutoff)
      .reduce((s, m) => s + m.quantity, 0);
    const avgDaily = totalOut / 30;
    if (avgDaily <= 0) return null;
    return Math.round(p.currentStock / avgDaily);
  }

  forecastBadge(p: Product): { label: string; tone: BadgeTone } {
    const days = this.daysUntilStockout(p);
    if (days === 0) return { label: 'Out of stock', tone: 'danger' };
    if (days === null) return { label: 'No usage data', tone: 'neutral' };
    if (days <= 7) return { label: `${days}d left`, tone: 'danger' };
    if (days <= 30) return { label: `${days}d left`, tone: 'warning' };
    return { label: `${days}d left`, tone: 'primary' };
  }

  createPO(product: Product) {
    const qty = this.shortfall(product);
    this.router.navigate(['/purchasing/orders'], {
      queryParams: { preProduct: product.id, preProductName: product.name, preQty: qty, prePrice: product.unitPrice },
    });
  }
}
