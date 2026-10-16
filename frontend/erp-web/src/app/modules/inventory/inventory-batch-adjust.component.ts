import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { CardComponent } from '../../shared/components/card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ToastService } from '../../core/toast/toast.service';
import { InventoryService, Product } from './inventory.service';

const MOVEMENT_TYPE_OPTIONS: SelectOption[] = [
  { value: 'In', label: 'Stock In' },
  { value: 'Out', label: 'Stock Out' },
  { value: 'Adjustment', label: 'Adjustment' },
];

type AdjEntry = { movementType: string; quantity: number; note: string };

@Component({
  selector: 'app-inventory-batch-adjust',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, ButtonComponent, InputComponent,
    SelectComponent, BadgeComponent, SkeletonComponent, IconComponent, CardComponent,
    TableToolbarComponent, EmptyStateComponent],
  templateUrl: './inventory-batch-adjust.component.html',
})
export class InventoryBatchAdjustComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  products = signal<Product[]>([]);
  loading = signal(true);
  saving = signal(false);
  search = signal('');
  selectedIds = signal<Set<string>>(new Set());
  adjData: Record<string, AdjEntry> = {};

  readonly movementTypeOptions = MOVEMENT_TYPE_OPTIONS;

  get searchValue(): string { return this.search(); }
  set searchValue(v: string) { this.search.set(v); }

  filteredProducts = computed(() => {
    const q = this.search().toLowerCase();
    return this.products().filter(p =>
      p.isActive && (!q || p.name.toLowerCase().includes(q) || p.sku.toLowerCase().includes(q))
    );
  });

  selectedCount = computed(() => this.selectedIds().size);

  allSelected = computed(() => {
    const fp = this.filteredProducts();
    return fp.length > 0 && fp.every(p => this.selectedIds().has(p.id));
  });

  async ngOnInit() {
    this.loading.set(true);
    try { this.products.set(await this.inventoryService.getAll()); }
    finally { this.loading.set(false); }
  }

  isSelected(id: string): boolean { return this.selectedIds().has(id); }

  toggleSelect(id: string): void {
    const next = new Set(this.selectedIds());
    if (next.has(id)) {
      next.delete(id);
    } else {
      next.add(id);
      if (!this.adjData[id]) {
        this.adjData[id] = { movementType: 'Adjustment', quantity: 1, note: '' };
      }
    }
    this.selectedIds.set(next);
  }

  toggleAll(): void {
    const fp = this.filteredProducts();
    if (this.allSelected()) {
      const next = new Set(this.selectedIds());
      fp.forEach(p => next.delete(p.id));
      this.selectedIds.set(next);
    } else {
      const next = new Set(this.selectedIds());
      fp.forEach(p => {
        next.add(p.id);
        if (!this.adjData[p.id]) {
          this.adjData[p.id] = { movementType: 'Adjustment', quantity: 1, note: '' };
        }
      });
      this.selectedIds.set(next);
    }
  }

  clearAll(): void { this.selectedIds.set(new Set()); }

  getAdj(id: string): AdjEntry {
    if (!this.adjData[id]) {
      this.adjData[id] = { movementType: 'Adjustment', quantity: 1, note: '' };
    }
    return this.adjData[id];
  }

  stockTone(p: Product): BadgeTone {
    if (p.currentStock === 0) return 'danger';
    if (p.currentStock <= p.reorderLevel) return 'warning';
    return 'success';
  }

  async save() {
    const ids = [...this.selectedIds()];
    const items = ids
      .map(id => ({ id, adj: this.adjData[id] }))
      .filter(({ adj }) => adj && adj.quantity > 0);
    if (items.length === 0) {
      this.toast.error('Select at least one product with a quantity greater than 0.');
      return;
    }
    this.saving.set(true);
    try {
      await this.inventoryService.batchAdjustStock(items.map(({ id, adj }) => ({
        productId: id,
        movementType: adj.movementType,
        quantity: adj.quantity,
        note: adj.note || null,
      })));
      this.toast.success(`Adjusted ${items.length} product${items.length === 1 ? '' : 's'}.`);
      this.router.navigate(['/inventory/products']);
    } catch {
      this.toast.error('Failed to save adjustments.');
    } finally {
      this.saving.set(false);
    }
  }
}
