import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { InventoryService, StockItem, StockStatus } from './inventory.service';

@Component({
  selector: 'app-stock-items',
  standalone: true,
  imports: [
    FormsModule, DatePipe, RouterLink,
    BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, OrgCurrencyPipe,
  ],
  templateUrl: './stock-items.component.html',
})
export class StockItemsComponent implements OnInit {
  private readonly svc = inject(InventoryService);
  protected readonly router = inject(Router);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  saving = signal(false);
  items = signal<StockItem[]>([]);

  search = signal('');
  filterCategory = signal('');
  filterWarehouse = signal('');
  filterStatus = signal<StockStatus | ''>('');

  adjustingId = signal<string | null>(null);
  adjustQty = signal(0);
  adjustNotes = signal('');

  readonly categories = computed(() => [...new Set(this.items().map(i => i.category))].sort());
  readonly warehouses = computed(() => [...new Set(this.items().map(i => i.warehouse))].sort());

  readonly filtered = computed(() => {
    const q = this.search().toLowerCase();
    const cat = this.filterCategory();
    const wh = this.filterWarehouse();
    const st = this.filterStatus();
    return this.items().filter(i => {
      if (q && !i.name.toLowerCase().includes(q) && !i.sku.toLowerCase().includes(q)) return false;
      if (cat && i.category !== cat) return false;
      if (wh && i.warehouse !== wh) return false;
      if (st && i.status !== st) return false;
      return true;
    });
  });

  readonly totalValue = computed(() => this.items().reduce((s, i) => s + i.totalValue, 0));
  readonly lowStockCount = computed(() => this.items().filter(i => i.status === 'LowStock').length);
  readonly outOfStockCount = computed(() => this.items().filter(i => i.status === 'OutOfStock').length);

  statusTone(status: StockStatus): BadgeTone {
    if (status === 'InStock') return 'success';
    if (status === 'LowStock') return 'warning';
    if (status === 'OutOfStock') return 'danger';
    return 'neutral';
  }

  openAdjust(item: StockItem): void {
    this.adjustingId.set(item.id);
    this.adjustQty.set(0);
    this.adjustNotes.set('');
  }

  async saveAdjust(item: StockItem): Promise<void> {
    if (this.adjustQty() === 0) { this.adjustingId.set(null); return; }
    this.saving.set(true);
    try {
      const updated = await this.svc.adjustStock(item.id, this.adjustQty(), this.adjustNotes());
      this.items.update(list => list.map(i => i.id === updated.id ? updated : i));
    } finally {
      this.saving.set(false);
      this.adjustingId.set(null);
    }
  }

  async ngOnInit(): Promise<void> {
    const result = await this.svc.getItems().catch(() => [] as StockItem[]);
    this.items.set(result);
    this.loading.set(false);
  }
}
