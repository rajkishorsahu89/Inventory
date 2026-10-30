import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { InventoryService, MovementType, StockItem, StockMovement } from './inventory.service';

@Component({
  selector: 'app-stock-movements',
  standalone: true,
  imports: [
    FormsModule, DatePipe, RouterLink,
    BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, OrgCurrencyPipe,
  ],
  templateUrl: './stock-movements.component.html',
})
export class StockMovementsComponent implements OnInit {
  private readonly svc = inject(InventoryService);

  loading = signal(true);
  saving = signal(false);
  movements = signal<StockMovement[]>([]);
  items = signal<StockItem[]>([]);

  filterType = signal<MovementType | ''>('');
  filterFrom = signal('');
  filterTo = signal('');

  showForm = signal(false);
  formItemId = signal('');
  formItemSearch = signal('');
  formType = signal<MovementType>('Receipt');
  formQty = signal(0);
  formRef = signal('');
  formWarehouse = signal('');
  formNotes = signal('');

  readonly filteredItems = computed(() => {
    const q = this.formItemSearch().toLowerCase();
    if (!q) return this.items().slice(0, 10);
    return this.items().filter(i =>
      i.name.toLowerCase().includes(q) || i.sku.toLowerCase().includes(q)
    ).slice(0, 10);
  });

  readonly filtered = computed(() => {
    const type = this.filterType();
    const from = this.filterFrom();
    const to = this.filterTo();
    return this.movements().filter(m => {
      if (type && m.movementType !== type) return false;
      if (from && m.date < from) return false;
      if (to && m.date > to) return false;
      return true;
    });
  });

  movementTone(type: MovementType): BadgeTone {
    if (type === 'Receipt') return 'success';
    if (type === 'Issue') return 'warning';
    if (type === 'Transfer') return 'primary';
    if (type === 'Return') return 'primary';
    return 'neutral';
  }

  selectItem(item: StockItem): void {
    this.formItemId.set(item.id);
    this.formItemSearch.set(`${item.sku} — ${item.name}`);
    this.formWarehouse.set(item.warehouse);
  }

  async submitMovement(): Promise<void> {
    if (!this.formItemId() || this.formQty() === 0) return;
    this.saving.set(true);
    try {
      const m = await this.svc.addMovement({
        stockItemId: this.formItemId(),
        movementType: this.formType(),
        quantity: this.formQty(),
        reference: this.formRef(),
        warehouse: this.formWarehouse(),
        notes: this.formNotes() || undefined,
      });
      this.movements.update(list => [m, ...list]);
      this.showForm.set(false);
      this.formItemId.set('');
      this.formItemSearch.set('');
      this.formQty.set(0);
      this.formRef.set('');
      this.formNotes.set('');
    } finally {
      this.saving.set(false);
    }
  }

  async ngOnInit(): Promise<void> {
    const [movements, items] = await Promise.allSettled([
      this.svc.getMovements(),
      this.svc.getItems(),
    ]);
    if (movements.status === 'fulfilled') this.movements.set(movements.value);
    if (items.status === 'fulfilled') this.items.set(items.value);
    this.loading.set(false);
  }
}
