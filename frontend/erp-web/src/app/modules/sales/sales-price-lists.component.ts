import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { ToastService } from '../../core/toast/toast.service';
import { SalesService, PriceList } from './sales.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

@Component({
  selector: 'app-sales-price-lists',
  standalone: true,
  imports: [FormsModule, DecimalPipe, PageHeaderComponent, ButtonComponent, BadgeComponent,
    SkeletonComponent, ModalComponent, EmptyStateComponent, IconComponent, InputComponent,
    SelectComponent, OrgCurrencyPipe],
  templateUrl: './sales-price-lists.component.html',
})
export class SalesPriceListsComponent implements OnInit {
  private readonly service = inject(SalesService);
  private readonly inventoryService = inject(InventoryService);
  private readonly toast = inject(ToastService);
  readonly orgCurrency = inject(OrgCurrencyService);

  priceLists = signal<PriceList[]>([]);
  products = signal<Product[]>([]);
  loading = signal(true);
  expandedId = signal<string | null>(null);
  actingId = signal<string | null>(null);

  // Create/edit modal
  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  editingId = signal<string | null>(null);
  form = { name: '', description: '', isActive: true };

  // Add line modal
  showLineModal = signal(false);
  lineModalListId = signal<string | null>(null);
  lineSaving = signal(false);
  lineError = signal('');
  lineForm = { productId: '', productName: '', unitPrice: 0 };

  productOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select product —' },
    ...this.products().filter(p => p.isActive).map(p => ({ value: p.id, label: p.name })),
  ]);

  async ngOnInit() {
    const [, products] = await Promise.all([this.load(), this.inventoryService.getAll()]);
    this.products.set(products);
  }

  private async load() {
    this.loading.set(true);
    try { this.priceLists.set(await this.service.getPriceLists()); }
    finally { this.loading.set(false); }
  }

  toggle(id: string) { this.expandedId.set(this.expandedId() === id ? null : id); }

  openAdd() {
    this.editingId.set(null);
    this.form = { name: '', description: '', isActive: true };
    this.modalError.set('');
    this.showModal.set(true);
  }

  openEdit(pl: PriceList) {
    this.editingId.set(pl.id);
    this.form = { name: pl.name, description: pl.description ?? '', isActive: pl.isActive };
    this.modalError.set('');
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }

  async save() {
    if (!this.form.name.trim()) { this.modalError.set('Name is required.'); return; }
    this.saving.set(true);
    try {
      const id = this.editingId();
      if (id) {
        await this.service.updatePriceList(id, { name: this.form.name, description: this.form.description || null, isActive: this.form.isActive });
        this.toast.success('Price list updated.');
      } else {
        await this.service.createPriceList({ name: this.form.name, description: this.form.description || null });
        this.toast.success('Price list created.');
      }
      await this.load();
      this.closeModal();
    } catch { this.modalError.set('Failed to save price list.'); }
    finally { this.saving.set(false); }
  }

  async deletePriceList(id: string) {
    this.actingId.set(id);
    try { await this.service.deletePriceList(id); await this.load(); this.toast.success('Price list deleted.'); }
    catch { this.toast.error('Could not delete price list.'); }
    finally { this.actingId.set(null); }
  }

  openAddLine(listId: string) {
    this.lineModalListId.set(listId);
    this.lineForm = { productId: '', productName: '', unitPrice: 0 };
    this.lineError.set('');
    this.showLineModal.set(true);
  }

  closeLineModal() { this.showLineModal.set(false); }

  pickProduct(productId: string) {
    const p = this.products().find(p => p.id === productId);
    if (p) {
      this.lineForm.productName = p.name;
      this.lineForm.unitPrice = p.unitPrice;
    }
  }

  async saveLine() {
    if (!this.lineForm.productId) { this.lineError.set('Select a product.'); return; }
    if (this.lineForm.unitPrice <= 0) { this.lineError.set('Price must be greater than 0.'); return; }
    const listId = this.lineModalListId();
    if (!listId) return;
    this.lineSaving.set(true);
    try {
      await this.service.upsertPriceListLine(listId, {
        productId: this.lineForm.productId,
        productName: this.lineForm.productName,
        unitPrice: this.lineForm.unitPrice,
      });
      await this.load();
      this.closeLineModal();
      this.toast.success('Price updated.');
    } catch { this.lineError.set('Failed to save line.'); }
    finally { this.lineSaving.set(false); }
  }

  async removeLine(listId: string, productId: string) {
    try { await this.service.removePriceListLine(listId, productId); await this.load(); }
    catch { this.toast.error('Could not remove line.'); }
  }
}
