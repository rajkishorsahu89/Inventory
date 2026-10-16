import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { InventoryService, Product } from './inventory.service';

@Component({
  selector: 'app-inventory-cycle-count',
  standalone: true,
  imports: [FormsModule, DecimalPipe, PageHeaderComponent, StatCardComponent,
    ButtonComponent, BadgeComponent, CardComponent, IconComponent,
    SkeletonComponent, InputComponent, TableToolbarComponent, EmptyStateComponent],
  templateUrl: './inventory-cycle-count.component.html',
})
export class InventoryCycleCountComponent implements OnInit {
  private readonly service = inject(InventoryService);
  private readonly toast = inject(ToastService);

  state = signal<'idle' | 'counting' | 'review' | 'done'>('idle');
  products = signal<Product[]>([]);
  loading = signal(true);
  saving = signal(false);
  search = signal('');
  startedAt = signal<Date | null>(null);

  entries = signal<{ productId: string; name: string; sku: string; unit: string; systemStock: number; physicalCount: number | null }[]>([]);

  lastResult = signal<{
    date: Date;
    totalCounted: number;
    totalProducts: number;
    adjustments: { name: string; sku: string; unit: string; systemStock: number; physicalCount: number; diff: number; type: 'In' | 'Out' }[];
  } | null>(null);

  filteredEntries = computed(() => {
    const s = this.search().toLowerCase();
    return this.entries().filter(e => !s || e.name.toLowerCase().includes(s) || e.sku.toLowerCase().includes(s));
  });

  get discrepancies() { return this.entries().filter(e => e.physicalCount !== null && e.physicalCount !== e.systemStock); }
  get countedCount() { return this.entries().filter(e => e.physicalCount !== null).length; }

  totalProducts = computed(() => this.products().length);
  inStockCount = computed(() => this.products().filter(p => p.currentStock > p.reorderLevel).length);
  lowStockCount = computed(() => this.products().filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel).length);
  outOfStockCount = computed(() => this.products().filter(p => p.currentStock === 0).length);

  startCount() {
    this.entries.set(this.products().map(p => ({
      productId: p.id, name: p.name, sku: p.sku, unit: p.unit,
      systemStock: p.currentStock, physicalCount: null,
    })));
    this.startedAt.set(new Date());
    this.state.set('counting');
  }

  goToReview() { this.state.set('review'); }
  backToCounting() { this.state.set('counting'); }

  async confirmAdjustments() {
    const discrepancies = this.discrepancies;
    const countDate = this.startedAt() ?? new Date();
    const items = discrepancies.map(e => {
      const diff = (e.physicalCount ?? 0) - e.systemStock;
      return {
        productId: e.productId,
        movementType: (diff > 0 ? 'In' : 'Out') as 'In' | 'Out',
        quantity: Math.abs(diff),
        note: `Cycle count (${countDate.toLocaleDateString()})`,
      };
    });
    if (items.length === 0) {
      this.lastResult.set({ date: countDate, totalCounted: this.countedCount, totalProducts: this.entries().length, adjustments: [] });
      this.state.set('done');
      this.entries.set([]);
      this.startedAt.set(null);
      return;
    }
    this.saving.set(true);
    try {
      await this.service.batchAdjustStock(items);
      this.lastResult.set({
        date: countDate,
        totalCounted: this.countedCount,
        totalProducts: this.entries().length,
        adjustments: discrepancies.map((e, i) => ({
          name: e.name,
          sku: e.sku,
          unit: e.unit,
          systemStock: e.systemStock,
          physicalCount: e.physicalCount!,
          diff: e.physicalCount! - e.systemStock,
          type: items[i].movementType,
        })),
      });
      this.toast.success(`${items.length} adjustment${items.length !== 1 ? 's' : ''} posted.`);
      this.products.set(await this.service.getAll());
      this.state.set('done');
      this.entries.set([]);
      this.startedAt.set(null);
    } catch { this.toast.error('Failed to post adjustments.'); }
    finally { this.saving.set(false); }
  }

  diffTone(e: { physicalCount: number | null; systemStock: number }): BadgeTone {
    if (e.physicalCount === null) return 'neutral';
    const diff = e.physicalCount - e.systemStock;
    if (diff === 0) return 'success';
    return diff > 0 ? 'primary' : 'danger';
  }

  diffLabel(e: { physicalCount: number | null; systemStock: number }): string {
    if (e.physicalCount === null) return 'Not counted';
    const diff = e.physicalCount - e.systemStock;
    if (diff === 0) return 'Match';
    return diff > 0 ? `+${diff}` : `${diff}`;
  }

  async ngOnInit() {
    this.loading.set(true);
    try { this.products.set(await this.service.getAll()); } finally { this.loading.set(false); }
  }
}
