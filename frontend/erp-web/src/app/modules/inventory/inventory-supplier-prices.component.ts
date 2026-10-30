import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { InventoryService, Product, SupplierProduct, CreateSupplierProductRequest } from './inventory.service';
import { PurchasingService } from '../purchasing/purchasing.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
@Component({
  selector: 'app-inventory-supplier-prices',
  standalone: true,
  imports: [
    FormsModule, DecimalPipe, PageHeaderComponent, StatCardComponent, ButtonComponent,
    BadgeComponent, IconComponent, SkeletonComponent, ModalComponent,
    InputComponent, SelectComponent, TableToolbarComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './inventory-supplier-prices.component.html',
})
export class InventorySupplierPricesComponent implements OnInit {
  private readonly service = inject(InventoryService);
  private readonly purchasing = inject(PurchasingService);
  private readonly toast = inject(ToastService);

  supplierProducts = signal<SupplierProduct[]>([]);
  products = signal<Product[]>([]);
  suppliers = signal<any[]>([]);
  loading = signal(true);
  saving = signal(false);
  search = signal('');
  showModal = signal(false);
  editingId = signal<string | null>(null);
  modalError = signal('');

  form = { supplierId: '', productId: '', supplierSku: '', unitPrice: 0, leadTimeDays: 7, isPreferred: false };

  filtered = computed(() => {
    const s = this.search().toLowerCase();
    return this.supplierProducts().filter(sp =>
      !s || sp.productName.toLowerCase().includes(s) ||
      sp.supplierName.toLowerCase().includes(s) ||
      sp.sku?.toLowerCase().includes(s)
    );
  });

  productOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select product —' },
    ...this.products().map(p => ({ value: p.id, label: `${p.name} (${p.sku})` })),
  ]);

  supplierOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select supplier —' },
    ...this.suppliers().map(s => ({ value: s.id, label: s.name })),
  ]);

  totalLinked = computed(() => new Set(this.supplierProducts().map(sp => sp.productId)).size);
  preferredCount = computed(() => this.supplierProducts().filter(sp => sp.isPreferred).length);
  avgLeadTime = computed(() => {
    const all = this.supplierProducts();
    if (!all.length) return 0;
    return Math.round(all.reduce((s, sp) => s + (sp.leadTimeDays ?? 0), 0) / all.length);
  });

  async ngOnInit() {
    try {
      const [products, suppliers] = await Promise.all([
        this.service.getAll(),
        this.purchasing.getSuppliers(),
      ]);
      this.products.set(products);
      this.suppliers.set(suppliers);
      this.supplierProducts.set(await this.service.getSupplierProducts());
    } finally {
      this.loading.set(false);
    }
  }

  openAdd() {
    this.editingId.set(null);
    this.form = { supplierId: '', productId: '', supplierSku: '', unitPrice: 0, leadTimeDays: 7, isPreferred: false };
    this.modalError.set('');
    this.showModal.set(true);
  }

  openEdit(sp: SupplierProduct) {
    this.editingId.set(sp.id);
    this.form = {
      supplierId: sp.supplierId,
      productId: sp.productId,
      supplierSku: sp.supplierSku ?? '',
      unitPrice: sp.unitPrice,
      leadTimeDays: sp.leadTimeDays ?? 7,
      isPreferred: sp.isPreferred,
    };
    this.modalError.set('');
    this.showModal.set(true);
  }

  closeModal() {
    this.showModal.set(false);
    this.editingId.set(null);
    this.modalError.set('');
  }

  async save() {
    if (!this.form.supplierId) { this.modalError.set('Please select a supplier.'); return; }
    if (!this.form.productId) { this.modalError.set('Please select a product.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    const product = this.products().find(p => p.id === this.form.productId);
    const supplier = this.suppliers().find(s => s.id === this.form.supplierId);
    const req: CreateSupplierProductRequest = {
      supplierId: this.form.supplierId,
      supplierName: supplier?.name ?? '',
      productId: this.form.productId,
      productName: product?.name ?? '',
      sku: product?.sku ?? '',
      supplierSku: this.form.supplierSku.trim() || null,
      unitPrice: this.form.unitPrice,
      leadTimeDays: this.form.leadTimeDays,
      isPreferred: this.form.isPreferred,
    };
    try {
      const id = this.editingId();
      if (id) {
        await this.service.updateSupplierProduct(id, req);
      } else {
        await this.service.createSupplierProduct(req);
      }
      this.supplierProducts.set(await this.service.getSupplierProducts());
      this.closeModal();
    } catch {
      this.modalError.set('Failed to save. Please try again.');
    }
    this.saving.set(false);
  }

  async remove(id: string) {
    try {
      await this.service.deleteSupplierProduct(id);
      this.supplierProducts.set(await this.service.getSupplierProducts());
    } catch {
      this.toast.error('Failed to delete supplier product link.');
    }
  }

  async setPreferred(id: string) {
    try {
      await this.service.setPreferredSupplier(id);
      this.supplierProducts.set(await this.service.getSupplierProducts());
    } catch {
      this.toast.error('Failed to set preferred supplier.');
    }
  }
}
