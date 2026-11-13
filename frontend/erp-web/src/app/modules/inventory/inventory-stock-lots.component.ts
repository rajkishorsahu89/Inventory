import { Component, OnInit, signal, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { InventoryService, StockLot, CreateStockLotRequest, Product } from './inventory.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';

@Component({
  selector: 'app-inventory-stock-lots',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, BadgeComponent, InputComponent, SelectComponent, ModalComponent, IconComponent],
  templateUrl: './inventory-stock-lots.component.html',
})
export class InventoryStockLotsComponent implements OnInit {
  constructor(private inventoryService: InventoryService) {}
  private readonly toast = inject(ToastService);

  products = signal<Product[]>([]);
  selectedProductId = signal<string>('');
  lots = signal<StockLot[]>([]);
  loading = signal(false);
  saving = signal(false);
  consumeSaving = signal(false);
  showModal = signal(false);
  consumeId = signal<string | null>(null);
  modalError = signal<string | null>(null);

  form: CreateStockLotRequest = { productId: '', lotNumber: '', serialNumber: null, qty: 1, expiryDate: null };
  consumeQty = 1;

  readonly productOptions = computed<SelectOption[]>(() =>
    this.products().map(p => ({ value: p.id, label: `${p.name} (${p.sku})` }))
  );

  readonly expiringCount = computed(() => {
    const soon = new Date(); soon.setDate(soon.getDate() + 30);
    return this.lots().filter(l => l.expiryDate && new Date(l.expiryDate) <= soon && l.remainingQty > 0).length;
  });

  ngOnInit() { this.loadProducts(); }

  async loadProducts() {
    const products = await this.inventoryService.getAll();
    this.products.set(products);
    if (products.length > 0) {
      await this.onProductChange(products[0].id);
    }
  }

  async onProductChange(productId: string) {
    this.selectedProductId.set(productId);
    if (!productId) { this.lots.set([]); return; }
    this.loading.set(true);
    try { this.lots.set(await this.inventoryService.getStockLots(productId)); }
    finally { this.loading.set(false); }
  }

  openAdd() {
    this.form = { productId: this.selectedProductId() || '', lotNumber: '', serialNumber: null, qty: 1, expiryDate: null };
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }

  async save() {
    if (!this.form.productId || !this.form.lotNumber.trim() || this.form.qty <= 0) {
      this.modalError.set('Product, lot number, and qty are required.');
      return;
    }
    this.saving.set(true);
    this.modalError.set(null);
    try {
      await this.inventoryService.createStockLot(this.form);
      if (this.selectedProductId() === this.form.productId) {
        this.lots.set(await this.inventoryService.getStockLots(this.form.productId));
      }
      this.showModal.set(false);
    } catch (e: any) {
      this.modalError.set(e?.error?.message ?? 'Failed to create lot.');
    } finally {
      this.saving.set(false);
    }
  }

  startConsume(id: string) { this.consumeId.set(id); this.consumeQty = 1; }
  cancelConsume() { this.consumeId.set(null); }

  async consume(id: string) {
    this.consumeSaving.set(true);
    try {
      await this.inventoryService.consumeStockLot(id, this.consumeQty);
      this.lots.set(await this.inventoryService.getStockLots(this.selectedProductId()));
      this.consumeId.set(null);
    } catch (e: any) {
      this.toast.error(e?.error?.error ?? 'Failed to consume stock lot.');
    } finally { this.consumeSaving.set(false); }
  }

  expiryTone(lot: StockLot): 'danger' | 'warning' | 'neutral' {
    if (!lot.expiryDate) return 'neutral';
    const d = new Date(lot.expiryDate);
    const now = new Date();
    if (d < now) return 'danger';
    const warn = new Date(); warn.setDate(warn.getDate() + 30);
    if (d <= warn) return 'warning';
    return 'neutral';
  }
}
