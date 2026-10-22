import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { PurchasingService, PurchaseRfq, CreateRfqLineRequest, Supplier } from './purchasing.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-purchasing-rfq',
  standalone: true,
  imports: [FormsModule, CurrencyPipe, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-rfq.component.html',
})
export class PurchasingRfqComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  private readonly inventoryService = inject(InventoryService);
  private readonly toast = inject(ToastService);

  rfqs = signal<PurchaseRfq[]>([]);
  suppliers = signal<Supplier[]>([]);
  products = signal<Product[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  confirmConvert = signal<PurchaseRfq | null>(null);
  confirmCancel = signal<PurchaseRfq | null>(null);

  form = { supplierId: '', supplierName: '', expiryDate: '', notes: '' };
  formLines: { productId: string; productName: string; qty: number }[] = [];

  supplierOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select supplier —' },
    ...this.suppliers().map(s => ({ value: s.id, label: s.name })),
  ]);

  productOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select product —' },
    ...this.products().filter(p => p.isActive).map(p => ({ value: p.id, label: `${p.name} (${p.sku})` })),
  ]);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.rfqs().filter(r =>
      !q || r.supplierName.toLowerCase().includes(q) || r.rfqNumber.toLowerCase().includes(q) || r.status.toLowerCase().includes(q)
    );
  });

  totalDraft = computed(() => this.rfqs().filter(r => r.status === 'Draft').length);
  totalSent = computed(() => this.rfqs().filter(r => r.status === 'Sent').length);
  totalReceived = computed(() => this.rfqs().filter(r => r.status === 'Received').length);
  totalConverted = computed(() => this.rfqs().filter(r => r.status === 'Converted').length);

  async ngOnInit() {
    const [rfqs, suppliers, products] = await Promise.all([
      this.service.getRfqs(),
      this.service.getSuppliers(),
      this.inventoryService.getAll(),
    ]);
    this.rfqs.set(rfqs);
    this.suppliers.set(suppliers);
    this.products.set(products);
    this.loading.set(false);
  }

  openCreate() {
    const suppliers = this.suppliers();
    const autoId = suppliers.length === 1 ? suppliers[0].id : '';
    this.form = { supplierId: autoId, supplierName: suppliers.length === 1 ? suppliers[0].name : '', expiryDate: '', notes: '' };
    this.formLines = [{ productId: '', productName: '', qty: 1 }];
    this.modalError.set('');
    this.showModal.set(true);
  }

  onSupplierSelect() {
    const s = this.suppliers().find(x => x.id === this.form.supplierId);
    if (s) this.form.supplierName = s.name;
  }

  addLine() { this.formLines.push({ productId: '', productName: '', qty: 1 }); }
  removeLine(i: number) { this.formLines.splice(i, 1); }

  onProductSelect(i: number) {
    const p = this.products().find(x => x.id === this.formLines[i].productId);
    if (p) this.formLines[i].productName = p.name;
  }

  async saveCreate() {
    if (!this.form.supplierId) { this.modalError.set('Select a supplier.'); return; }
    if (this.formLines.length === 0 || this.formLines.some(l => !l.productId)) { this.modalError.set('Add at least one product.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      const lines: CreateRfqLineRequest[] = this.formLines.map(l => ({
        productId: l.productId, productName: l.productName, qty: l.qty,
      }));
      await this.service.createRfq({
        supplierId: this.form.supplierId,
        supplierName: this.form.supplierName,
        expiryDate: this.form.expiryDate || null,
        notes: this.form.notes || null,
        lines,
      });
      this.rfqs.set(await this.service.getRfqs());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create RFQ.'); }
    this.saving.set(false);
  }

  async send(r: PurchaseRfq) {
    this.actingId.set(r.id);
    try { await this.service.sendRfq(r.id); this.rfqs.set(await this.service.getRfqs()); }
    catch { this.toast.error('Failed to send RFQ.'); }
    this.actingId.set(null);
  }

  async markReceived(r: PurchaseRfq) {
    this.actingId.set(r.id);
    try { await this.service.markRfqReceived(r.id); this.rfqs.set(await this.service.getRfqs()); }
    catch { this.toast.error('Failed to mark received.'); }
    this.actingId.set(null);
  }

  async confirmAndConvert() {
    const r = this.confirmConvert();
    if (!r) return;
    this.confirmConvert.set(null);
    this.actingId.set(r.id);
    try { await this.service.convertRfqToOrder(r.id); this.rfqs.set(await this.service.getRfqs()); }
    catch { this.toast.error('Failed to convert RFQ.'); }
    this.actingId.set(null);
  }

  async confirmAndCancel() {
    const r = this.confirmCancel();
    if (!r) return;
    this.confirmCancel.set(null);
    this.actingId.set(r.id);
    try { await this.service.cancelRfq(r.id); this.rfqs.set(await this.service.getRfqs()); }
    catch { this.toast.error('Failed to cancel RFQ.'); }
    this.actingId.set(null);
  }

  toggleExpand(id: string) {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  tone(status: string): BadgeTone {
    if (status === 'Converted') return 'success';
    if (status === 'Received') return 'primary';
    if (status === 'Sent') return 'warning';
    if (status === 'Cancelled') return 'danger';
    return 'neutral';
  }
}
