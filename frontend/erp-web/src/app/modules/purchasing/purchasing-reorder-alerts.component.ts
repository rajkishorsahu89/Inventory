import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { PurchasingService } from './purchasing.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { AccountService } from '../../core/auth/account.service';

interface ReorderItem { product: Product; deficit: number; }

@Component({
  selector: 'app-purchasing-reorder-alerts',
  standalone: true,
  imports: [FormsModule, ButtonComponent, EmptyStateComponent, IconComponent, InputComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent],
  templateUrl: './purchasing-reorder-alerts.component.html',
})
export class PurchasingReorderAlertsComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  private readonly inventoryService = inject(InventoryService);
  private readonly accountService = inject(AccountService);
  private readonly toast = inject(ToastService);

  products = signal<Product[]>([]);
  loading = signal(true);
  search = signal('');
  currentUserName = signal('');

  alerts = computed<ReorderItem[]>(() =>
    this.products()
      .filter(p => p.reorderLevel > 0 && p.currentStock < p.reorderLevel && p.isActive)
      .map(p => ({ product: p, deficit: p.reorderLevel - p.currentStock }))
      .sort((a, b) => b.deficit - a.deficit)
  );

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.alerts().filter(a =>
      !q || a.product.name.toLowerCase().includes(q) || a.product.sku.toLowerCase().includes(q));
  });

  creating = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    const [products] = await Promise.all([
      this.inventoryService.getAll().catch(() => []),
      this.accountService.getProfile().then(p => this.currentUserName.set(`${p.firstName} ${p.lastName}`.trim())).catch(() => {}),
    ]);
    this.products.set(products);
    this.loading.set(false);
  }

  async createRequisition(item: ReorderItem): Promise<void> {
    this.creating.set(item.product.id);
    try {
      await this.service.createRequisition({
        requestedBy: this.currentUserName() || 'System',
        department: 'Procurement',
        notes: `Auto-generated from reorder alert. Current stock: ${item.product.currentStock}, Reorder point: ${item.product.reorderLevel}`,
        lines: [{
          productId: item.product.id,
          productName: item.product.name,
          qty: item.deficit,
          estimatedUnitPrice: item.product.unitPrice,
          notes: null,
        }],
      });
      this.toast.success(`Requisition created for ${item.product.name}.`);
    } catch { this.toast.error('Could not create requisition.'); }
    finally { this.creating.set(null); }
  }

  stockPct(product: Product): number {
    return product.reorderLevel > 0 ? Math.round((product.currentStock / product.reorderLevel) * 100) : 0;
  }
}
