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
import { RouterLink } from '@angular/router';
import { InventoryService, StockTransfer, StockTransferLine, Product, WarehouseMaster } from './inventory.service';

interface TransferLineForm {
  productId: string;
  productName: string;
  qty: number;
}

@Component({
  selector: 'app-inventory-transfers',
  standalone: true,
  imports: [FormsModule, DatePipe, RouterLink, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './inventory-transfers.component.html',
})
export class InventoryTransfersComponent implements OnInit {
  private readonly service = inject(InventoryService);
  private readonly toast = inject(ToastService);

  transfers = signal<StockTransfer[]>([]);
  products = signal<Product[]>([]);
  warehouses = signal<WarehouseMaster[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  confirmComplete = signal<StockTransfer | null>(null);
  confirmCancel = signal<StockTransfer | null>(null);

  fromLocation = signal('');
  toLocation = signal('');
  transferDate = signal('');
  transferNotes = signal('');
  lines = signal<TransferLineForm[]>([{ productId: '', productName: '', qty: 1 }]);

  productOptions = computed<SelectOption[]>(() =>
    this.products().filter(p => p.isActive).map(p => ({ value: p.id, label: `${p.name} (${p.sku}) — ${p.currentStock} ${p.unit}` }))
  );

  warehouseOptions = computed<SelectOption[]>(() =>
    this.warehouses().filter(w => w.isActive).map(w => ({ value: w.name, label: w.name + (w.description ? ` — ${w.description}` : '') }))
  );

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.transfers().filter(t => {
      if (!q) return true;
      const names = t.lines?.map(l => l.productName).join(' ') ?? t.productName;
      return names.toLowerCase().includes(q) || t.fromLocation.toLowerCase().includes(q) ||
        t.toLocation.toLowerCase().includes(q) || t.status.toLowerCase().includes(q);
    });
  });

  totalPending = computed(() => this.transfers().filter(t => t.status === 'Pending').length);
  totalCompleted = computed(() => this.transfers().filter(t => t.status === 'Completed').length);
  totalCancelled = computed(() => this.transfers().filter(t => t.status === 'Cancelled').length);

  async ngOnInit() {
    const [transfers, products, warehouses] = await Promise.all([
      this.service.getTransfers(),
      this.service.getAll(),
      this.service.getWarehouseMasters(),
    ]);
    this.transfers.set(transfers);
    this.products.set(products);
    this.warehouses.set(warehouses);
    this.loading.set(false);
  }

  openCreate() {
    const today = new Date().toISOString().slice(0, 10);
    this.fromLocation.set('');
    this.toLocation.set('');
    this.transferDate.set(today);
    this.transferNotes.set('');
    this.lines.set([{ productId: '', productName: '', qty: 1 }]);
    this.modalError.set('');
    this.showModal.set(true);
  }

  addLine() {
    this.lines.update(ls => [...ls, { productId: '', productName: '', qty: 1 }]);
  }

  removeLine(index: number) {
    this.lines.update(ls => ls.filter((_, i) => i !== index));
  }

  onProductSelect(index: number, productId: string) {
    const p = this.products().find(x => x.id === productId);
    this.lines.update(ls => ls.map((l, i) => i === index ? { ...l, productId, productName: p?.name ?? '' } : l));
  }

  updateLineQty(index: number, qty: number) {
    this.lines.update(ls => ls.map((l, i) => i === index ? { ...l, qty } : l));
  }

  async saveCreate() {
    const from = this.fromLocation().trim();
    const to = this.toLocation().trim();
    if (!from || !to) { this.modalError.set('From and To locations are required.'); return; }
    const lineData = this.lines();
    if (lineData.length === 0 || lineData.some(l => !l.productId)) {
      this.modalError.set('All lines must have a product selected.');
      return;
    }
    if (lineData.some(l => l.qty < 1)) { this.modalError.set('All quantities must be at least 1.'); return; }

    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.createTransfer({
        fromLocation: from,
        toLocation: to,
        transferDate: this.transferDate() || new Date().toISOString(),
        notes: this.transferNotes() || null,
        lines: lineData.map(l => ({ productId: l.productId, productName: l.productName, qty: l.qty })),
      });
      this.transfers.set(await this.service.getTransfers());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create transfer.'); }
    this.saving.set(false);
  }

  transferSummary(t: StockTransfer): string {
    if (t.lines && t.lines.length > 0) {
      return t.lines.map(l => `${l.qty} × ${l.productName}`).join(', ');
    }
    return `${t.qty} × ${t.productName}`;
  }

  transferProductLabel(t: StockTransfer): string {
    if (t.lines && t.lines.length > 1) return `${t.lines.length} products`;
    if (t.lines && t.lines.length === 1) return t.lines[0].productName;
    return t.productName;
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
