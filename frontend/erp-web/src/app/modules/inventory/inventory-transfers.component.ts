import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ToastService } from '../../core/toast/toast.service';
import { InventoryService, StockTransfer, Product } from './inventory.service';

@Component({
  selector: 'app-inventory-transfers',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './inventory-transfers.component.html',
})
export class InventoryTransfersComponent implements OnInit {
  private readonly service = inject(InventoryService);
  private readonly toast = inject(ToastService);

  transfers = signal<StockTransfer[]>([]);
  products = signal<Product[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  confirmComplete = signal<StockTransfer | null>(null);
  confirmCancel = signal<StockTransfer | null>(null);

  form = { productId: '', productName: '', fromLocation: '', toLocation: '', qty: 1, transferDate: '', notes: '' };

  productOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select product —' },
    ...this.products().filter(p => p.isActive).map(p => ({ value: p.id, label: `${p.name} (${p.sku}) — ${p.currentStock} ${p.unit}` })),
  ]);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.transfers().filter(t =>
      !q || t.productName.toLowerCase().includes(q) || t.fromLocation.toLowerCase().includes(q) ||
      t.toLocation.toLowerCase().includes(q) || t.status.toLowerCase().includes(q)
    );
  });

  totalPending = computed(() => this.transfers().filter(t => t.status === 'Pending').length);
  totalCompleted = computed(() => this.transfers().filter(t => t.status === 'Completed').length);
  totalCancelled = computed(() => this.transfers().filter(t => t.status === 'Cancelled').length);

  async ngOnInit() {
    const [transfers, products] = await Promise.all([
      this.service.getTransfers(),
      this.service.getAll(),
    ]);
    this.transfers.set(transfers);
    this.products.set(products);
    this.loading.set(false);
  }

  openCreate() {
    const today = new Date().toISOString().slice(0, 10);
    this.form = { productId: '', productName: '', fromLocation: '', toLocation: '', qty: 1, transferDate: today, notes: '' };
    this.modalError.set('');
    this.showModal.set(true);
  }

  onProductSelect() {
    const p = this.products().find(x => x.id === this.form.productId);
    if (p) this.form.productName = p.name;
  }

  async saveCreate() {
    if (!this.form.productId) { this.modalError.set('Select a product.'); return; }
    if (!this.form.fromLocation.trim() || !this.form.toLocation.trim()) { this.modalError.set('From and To locations are required.'); return; }
    if (this.form.qty < 1) { this.modalError.set('Quantity must be at least 1.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.createTransfer({
        productId: this.form.productId,
        productName: this.form.productName,
        fromLocation: this.form.fromLocation,
        toLocation: this.form.toLocation,
        qty: this.form.qty,
        transferDate: this.form.transferDate || new Date().toISOString(),
        notes: this.form.notes || null,
      });
      this.transfers.set(await this.service.getTransfers());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create transfer.'); }
    this.saving.set(false);
  }

  async confirmAndComplete() {
    const t = this.confirmComplete();
    if (!t) return;
    this.confirmComplete.set(null);
    this.actingId.set(t.id);
    try { await this.service.completeTransfer(t.id); this.transfers.set(await this.service.getTransfers()); }
    catch { this.toast.error('Failed to complete transfer.'); }
    this.actingId.set(null);
  }

  async confirmAndCancel() {
    const t = this.confirmCancel();
    if (!t) return;
    this.confirmCancel.set(null);
    this.actingId.set(t.id);
    try { await this.service.cancelTransfer(t.id); this.transfers.set(await this.service.getTransfers()); }
    catch { this.toast.error('Failed to cancel transfer.'); }
    this.actingId.set(null);
  }

  tone(status: string): BadgeTone {
    if (status === 'Completed') return 'success';
    if (status === 'Pending') return 'warning';
    if (status === 'Cancelled') return 'danger';
    return 'neutral';
  }
}
