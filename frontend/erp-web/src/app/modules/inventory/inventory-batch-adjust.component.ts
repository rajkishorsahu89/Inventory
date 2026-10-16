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
import { ToastService } from '../../core/toast/toast.service';
import { InventoryService, Product } from './inventory.service';

const MOVEMENT_TYPE_OPTIONS: SelectOption[] = [
  { value: 'In', label: 'Stock In' },
  { value: 'Out', label: 'Stock Out' },
  { value: 'Adjustment', label: 'Adjustment' },
];

@Component({
  selector: 'app-inventory-batch-adjust',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, ButtonComponent, InputComponent,
    SelectComponent, BadgeComponent, SkeletonComponent, IconComponent, CardComponent, TableToolbarComponent],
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

  readonly movementTypeOptions = MOVEMENT_TYPE_OPTIONS;

  get searchValue(): string { return this.search(); }
  set searchValue(v: string) { this.search.set(v); }

  adjustments: { productId: string; movementType: string; quantity: number; note: string; selected: boolean }[] = [];

  filteredProducts = computed(() => {
    const q = this.search().toLowerCase();
    return this.products().filter(p =>
      p.isActive && (!q || p.name.toLowerCase().includes(q) || p.sku.toLowerCase().includes(q))
    );
  });

  selectedCount = computed(() => this.adjustments.filter(a => a.selected).length);

  async ngOnInit() {
    this.loading.set(true);
    const products = await this.inventoryService.getAll();
    this.products.set(products);
    this.adjustments = products.map(p => ({
      productId: p.id,
      movementType: 'Adjustment',
      quantity: 0,
      note: '',
      selected: false,
    }));
    this.loading.set(false);
  }

  getAdjustment(productId: string) {
    return this.adjustments.find(a => a.productId === productId);
  }

  stockTone(p: Product): BadgeTone {
    if (p.currentStock === 0) return 'danger';
    if (p.currentStock <= p.reorderLevel) return 'warning';
    return 'success';
  }

  toggleAll(checked: boolean) {
    for (const a of this.adjustments) a.selected = checked;
  }

  async save() {
    const items = this.adjustments.filter(a => a.selected && a.quantity > 0);
    if (items.length === 0) { this.toast.error('Select at least one product with a quantity.'); return; }
    this.saving.set(true);
    try {
      await this.inventoryService.batchAdjustStock(items.map(a => ({
        productId: a.productId,
        movementType: a.movementType,
        quantity: a.quantity,
        note: a.note || null,
      })));
      this.toast.success(`Adjusted ${items.length} product(s).`);
      this.router.navigate(['/inventory/products']);
    } catch {
      this.toast.error('Failed to save adjustments.');
    } finally {
      this.saving.set(false);
    }
  }
}
