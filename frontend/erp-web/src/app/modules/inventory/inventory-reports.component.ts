import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InventoryService, Product } from './inventory.service';

@Component({
  selector: 'app-inventory-reports',
  standalone: true,
  imports: [DecimalPipe, AiReportPanelComponent, BadgeComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './inventory-reports.component.html',
})
export class InventoryReportsComponent implements OnInit {
  private readonly service = inject(InventoryService);
  protected readonly aiFeature = inject(AiFeatureService);

  products = signal<Product[]>([]);
  loading = signal(true);
  activeTab = signal<'overview' | 'value' | 'movement'>('overview');
  showAiPanel = signal(false);

  // --- overview stats ---
  totalProducts = computed(() => this.products().length);
  inStockCount = computed(() => this.products().filter(p => p.currentStock > p.reorderLevel).length);
  lowStockCount = computed(() => this.products().filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel).length);
  outOfStockCount = computed(() => this.products().filter(p => p.currentStock === 0).length);
  totalValue = computed(() => this.products().reduce((s, p) => s + p.currentStock * p.unitPrice, 0));

  // --- category breakdown ---
  categoryBreakdown = computed(() => {
    const map = new Map<string, { count: number; value: number }>();
    for (const p of this.products()) {
      const cat = p.category ?? 'Uncategorized';
      const e = map.get(cat) ?? { count: 0, value: 0 };
      map.set(cat, { count: e.count + 1, value: e.value + p.currentStock * p.unitPrice });
    }
    return [...map.entries()]
      .map(([name, d]) => ({ name, ...d }))
      .sort((a, b) => b.value - a.value);
  });

  maxCatValue = computed(() => Math.max(...this.categoryBreakdown().map(c => c.value), 1));

  // --- top by value ---
  topByValue = computed(() =>
    [...this.products()]
      .filter(p => p.currentStock > 0)
      .map(p => ({ ...p, bookValue: p.currentStock * p.unitPrice }))
      .sort((a, b) => b.bookValue - a.bookValue)
      .slice(0, 10)
  );

  maxBookValue = computed(() => Math.max(...this.topByValue().map(p => p.bookValue), 1));

  atRiskValue = computed(() =>
    this.products()
      .filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel)
      .reduce((s, p) => s + p.currentStock * p.unitPrice, 0)
  );

  // --- attention list ---
  needsAttention = computed(() =>
    [...this.products()]
      .filter(p => p.currentStock <= p.reorderLevel)
      .sort((a, b) => a.currentStock - b.currentStock)
      .slice(0, 15)
  );

  stockTone(p: Product): BadgeTone {
    if (p.currentStock === 0) return 'danger';
    if (p.currentStock <= p.reorderLevel) return 'warning';
    return 'success';
  }

  stockLabel(p: Product): string {
    if (p.currentStock === 0) return 'Out of stock';
    return 'Low stock';
  }

  async ngOnInit() {
    this.loading.set(true);
    try { this.products.set(await this.service.getAll()); } finally { this.loading.set(false); }
  }
}
