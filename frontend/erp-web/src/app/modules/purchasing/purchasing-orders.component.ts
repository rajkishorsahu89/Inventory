import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';
import { BadgeTone } from '../../shared/components/badge.component';
import { ToastService } from '../../core/toast/toast.service';
import { PurchasingService, PurchaseOrder, Supplier, CreatePoLineRequest } from './purchasing.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { WorkflowsService, WorkflowInstance } from '../workflows/workflows.service';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-purchasing-orders',
  standalone: true,
  imports: [FormsModule, DecimalPipe, DatePipe, RouterLink, PageHeaderComponent, StatCardComponent,
    TableToolbarComponent, ButtonComponent, InputComponent, SelectComponent,
    BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-orders.component.html',
})
export class PurchasingOrdersComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly inventoryService = inject(InventoryService);
  private readonly toast = inject(ToastService);
  private readonly workflowsSvc = inject(WorkflowsService);

  orders = signal<PurchaseOrder[]>([]);
  pendingWorkflowIds = signal<Set<string>>(new Set());
  suppliers = signal<Supplier[]>([]);
  products = signal<Product[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  confirmApprove = signal<PurchaseOrder | null>(null);
  confirmReceive = signal<PurchaseOrder | null>(null);

  readonly taxRateOptions: SelectOption[] = [
    { value: '0', label: 'No Tax (0%)' },
    { value: '5', label: 'GST 5%' },
    { value: '12', label: 'GST 12%' },
    { value: '18', label: 'GST 18%' },
    { value: '28', label: 'GST 28%' },
  ];

  form = { supplierId: '', expectedDate: '', notes: '', currency: 'INR', exchangeRate: 1 };

  readonly currencyOptions: SelectOption[] = [
    { value: 'INR', label: 'INR – Indian Rupee' },
    { value: 'USD', label: 'USD – US Dollar' },
    { value: 'EUR', label: 'EUR – Euro' },
    { value: 'GBP', label: 'GBP – British Pound' },
    { value: 'AED', label: 'AED – UAE Dirham' },
    { value: 'SGD', label: 'SGD – Singapore Dollar' },
    { value: 'JPY', label: 'JPY – Japanese Yen' },
    { value: 'CNY', label: 'CNY – Chinese Yuan' },
    { value: 'AUD', label: 'AUD – Australian Dollar' },
    { value: 'CAD', label: 'CAD – Canadian Dollar' },
  ];

  isForeignCurrency(currency: string): boolean { return currency !== 'INR'; }
  formLines: { productId: string; productName: string; orderedQty: number; unitPrice: number; taxRate: string }[] = [];

  get supplierOptions(): SelectOption[] {
    return this.suppliers().map(s => ({ value: s.id, label: s.name }));
  }

  get selectedSupplierName(): string {
    return this.suppliers().find(s => s.id === this.form.supplierId)?.name ?? '';
  }

  productOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select product' },
    ...this.products().filter(p => p.isActive).map(p => ({
      value: p.id,
      label: `${p.name} (${p.currentStock} ${p.unit} · ${this.orgCurrency.symbol()}${p.unitPrice})`,
    })),
  ]);

  filteredOrders = computed(() => {
    const q = this.search().toLowerCase();
    return this.orders().filter(o =>
      !q || o.poNumber.toLowerCase().includes(q) || o.supplierName.toLowerCase().includes(q)
    );
  });

  draftCount = computed(() => this.orders().filter(o => o.status === 'Draft').length);
  pendingApprovalCount = computed(() => this.orders().filter(o => o.status === 'Submitted').length);
  toReceiveCount = computed(() => this.orders().filter(o => o.status === 'Approved').length);

  statusTone(status: string): BadgeTone {
    return ({ Draft: 'neutral', Submitted: 'warning', Approved: 'primary', Received: 'success', Cancelled: 'danger' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  async ngOnInit() {
    const [, products] = await Promise.all([this.load(), this.inventoryService.getAll()]);
    this.products.set(products);
  }

  private async load() {
    this.loading.set(true);
    try {
      const [orders, suppliers] = await Promise.all([
        this.service.getOrders(),
        this.service.getSuppliers(),
      ]);
      this.orders.set(orders); this.suppliers.set(suppliers);
      this.workflowsSvc.getPendingEntityIds('PurchaseOrder').then(ids => this.pendingWorkflowIds.set(new Set(ids))).catch(() => {});
    } finally { this.loading.set(false); }
  }

  hasPendingWorkflow(id: string) { return this.pendingWorkflowIds().has(id); }

  workflowInstances = signal<Map<string, WorkflowInstance | null>>(new Map());

  async loadWorkflowInstance(orderId: string) {
    if (this.workflowInstances().has(orderId)) return;
    try {
      const inst = await this.workflowsSvc.getInstanceByEntity('PurchaseOrder', orderId);
      this.workflowInstances.update(m => { const c = new Map(m); c.set(orderId, inst); return c; });
    } catch { this.workflowInstances.update(m => { const c = new Map(m); c.set(orderId, null); return c; }); }
  }

  workflowInstance(id: string) { return this.workflowInstances().get(id) ?? null; }

  toggleExpand(id: string) {
    this.expandedId.set(this.expandedId() === id ? null : id);
    if (this.expandedId() === id) this.loadWorkflowInstance(id);
  }

  openAdd() {
    const suppliers = this.suppliers();
    this.form = { supplierId: suppliers.length === 1 ? suppliers[0].id : '', expectedDate: '', notes: '', currency: 'INR', exchangeRate: 1 };
    this.formLines = [{ productId: '', productName: '', orderedQty: 1, unitPrice: 0, taxRate: '0' }];
    this.modalError.set('');
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }
  addLine() { this.formLines.push({ productId: '', productName: '', orderedQty: 1, unitPrice: 0, taxRate: '0' }); }
  removeLine(i: number) { this.formLines.splice(i, 1); }

  pickProduct(i: number, productId: string) {
    const p = this.products().find(p => p.id === productId);
    if (p) {
      this.formLines[i].productName = p.name;
      this.formLines[i].unitPrice = p.unitPrice;
      this.formLines[i].taxRate = String(p.taxRatePercent ?? 0);
    } else {
      this.formLines[i].productName = '';
      this.formLines[i].unitPrice = 0;
    }
  }

  private parseTaxRate(t: string): number { return parseFloat(t) || 0; }
  formLineTax(l: { orderedQty: number; unitPrice: number; taxRate: string }) { return l.orderedQty * l.unitPrice * this.parseTaxRate(l.taxRate) / 100; }
  formLineTotal(l: { orderedQty: number; unitPrice: number; taxRate: string }) { return l.orderedQty * l.unitPrice + this.formLineTax(l); }
  formSubtotal() { return this.formLines.reduce((s, l) => s + l.orderedQty * l.unitPrice, 0); }
  formTax() { return this.formLines.reduce((s, l) => s + this.formLineTax(l), 0); }
  formTotal() { return this.formSubtotal() + this.formTax(); }

  lineTotal(line: typeof this.formLines[0]) { return line.orderedQty * line.unitPrice; }
  orderSubtotal(o: PurchaseOrder) { return o.lines.reduce((s, l) => s + l.orderedQty * l.unitPrice, 0); }
  orderTax(o: PurchaseOrder) { return o.lines.reduce((s, l) => s + l.orderedQty * l.unitPrice * l.taxRatePercent / 100, 0); }
  orderTotal(o: PurchaseOrder) { return this.orderSubtotal(o) + this.orderTax(o); }

  async submit() {
    if (!this.form.supplierId) { this.modalError.set('Select a supplier.'); return; }
    if (this.formLines.length === 0) { this.modalError.set('Add at least one line.'); return; }
    this.saving.set(true);
    try {
      await this.service.createOrder({
        supplierId: this.form.supplierId, supplierName: this.selectedSupplierName,
        expectedDate: this.form.expectedDate || null, notes: this.form.notes || null,
        lines: this.formLines.map(l => ({ ...l, taxRatePercent: parseFloat(l.taxRate) || 0 })),
        currency: this.form.currency || 'INR', exchangeRate: this.form.exchangeRate || 1,
      });
      await this.load(); this.closeModal();
    } catch { this.modalError.set('Failed to create order.'); } finally { this.saving.set(false); }
  }

  async action(id: string, fn: () => Promise<void>) {
    this.actingId.set(id);
    try { await fn(); await this.load(); } catch { } finally { this.actingId.set(null); }
  }

  submit$ = (id: string) => this.action(id, () => this.service.submitOrder(id));
  approve$ = (id: string) => this.action(id, () => this.service.approveOrder(id));
  receive$ = (id: string) => this.action(id, () => this.service.receiveOrder(id));
  cancel$ = (id: string) => this.action(id, () => this.service.cancelOrder(id));

  async doApprove() {
    const o = this.confirmApprove();
    if (!o) return;
    this.confirmApprove.set(null);
    await this.approve$(o.id);
  }

  async doReceive() {
    const o = this.confirmReceive();
    if (!o) return;
    this.confirmReceive.set(null);
    await this.receive$(o.id);
  }

  private readonly statusOrder = ['Draft', 'Submitted', 'Approved', 'Received'];

  stepStatus(orderStatus: string, step: string): 'done' | 'current' | 'pending' {
    if (orderStatus === 'Cancelled') return 'pending';
    const orderIdx = this.statusOrder.indexOf(orderStatus);
    const stepIdx = this.statusOrder.indexOf(step);
    if (stepIdx < orderIdx) return 'done';
    if (stepIdx === orderIdx) return 'current';
    return 'pending';
  }

  exportCsv(): void {
    const rows = this.filteredOrders();
    const header = ['PO Number', 'Supplier', 'Status', 'Order Date', 'Expected Date', 'Lines', `Total (${this.orgCurrency.symbol()})`];
    const lines = rows.map(o => [
      o.poNumber, o.supplierName, o.status, o.orderDate,
      o.expectedDate ?? '', o.lines.length.toString(), this.orderTotal(o).toFixed(2),
    ].map(v => `"${String(v).replace(/"/g, '""')}"`).join(','));
    const csv = [header.join(','), ...lines].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = 'purchase-orders.csv'; a.click();
    URL.revokeObjectURL(url);
  }

  async downloadPdf(order: PurchaseOrder) {
    try {
      const blob = await this.service.downloadPurchaseOrderPdf(order.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = `${order.poNumber}.pdf`; a.click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    } catch { this.toast.error('Could not download PDF.'); }
  }

  emailingId = signal<string | null>(null);

  async emailPo(order: PurchaseOrder) {
    this.emailingId.set(order.id);
    try {
      await this.service.emailPurchaseOrder(order.id);
      this.toast.success(`PO ${order.poNumber} emailed to supplier.`);
    } catch (err: unknown) {
      const msg = (err as { error?: { message?: string } })?.error?.message ?? 'Could not send email.';
      this.toast.error(msg);
    } finally {
      this.emailingId.set(null);
    }
  }
}
