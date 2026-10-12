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
import { InventoryService, Product } from './inventory.service';
import { PurchasingService, Supplier } from '../purchasing/purchasing.service';

@Component({
  selector: 'app-inventory-reorder',
  standalone: true,
  imports: [DecimalPipe, PageHeaderComponent, StatCardComponent, ButtonComponent,
    BadgeComponent, SkeletonComponent, IconComponent, CardComponent],
  templateUrl: './inventory-reorder.component.html',
})
export class InventoryReorderComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly purchasingService = inject(PurchasingService);
  private readonly router = inject(Router);

  products = signal<Product[]>([]);
  suppliers = signal<Supplier[]>([]);
  loading = signal(true);

  outOfStock = computed(() => this.products().filter(p => p.currentStock === 0));
  lowStock = computed(() => this.products().filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel));
  needsReorder = computed(() =>
    [...this.outOfStock(), ...this.lowStock()].sort((a, b) => a.currentStock - b.currentStock)
  );

  shortfall(p: Product): number {
    return Math.max(p.reorderLevel * 2 - p.currentStock, p.reorderLevel);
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
    this.loading.set(false);
  }

  createPO(product: Product) {
    const qty = this.shortfall(product);
    this.router.navigate(['/purchasing/orders'], {
      queryParams: { preProduct: product.id, preProductName: product.name, preQty: qty, prePrice: product.unitPrice },
    });
  }
}
