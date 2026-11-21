import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe, DatePipe } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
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
import { SalesService, SalesOrder, Customer, CreateSoLineRequest, PriceList } from './sales.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { WorkflowsService, WorkflowInstance } from '../workflows/workflows.service';
import { AccountService } from '../../core/auth/account.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-sales-orders',
  standalone: true,
  imports: [FormsModule, DecimalPipe, DatePipe, PageHeaderComponent, StatCardComponent,
    TableToolbarComponent, ButtonComponent, InputComponent, SelectComponent,
    BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './sales-orders.component.html',
})
export class SalesOrdersComponent implements OnInit {
  private readonly service = inject(SalesService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly inventoryService = inject(InventoryService);
  private readonly toast = inject(ToastService);
  private readonly workflowsSvc = inject(WorkflowsService);
  private readonly accountSvc = inject(AccountService);
  private readonly route = inject(ActivatedRoute);

  currentUserName = signal('');

  orders = signal<SalesOrder[]>([]);
  pendingWorkflowIds = signal<Set<string>>(new Set());
  customers = signal<Customer[]>([]);
  products = signal<Product[]>([]);
  priceLists = signal<PriceList[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  selectedOrder = signal<SalesOrder | null>(null);
  search = signal('');
  rejectingId = signal<string | null>(null);
  rejectReason = '';

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  form = { customerId: '', customerName: '', customerEmail: '', customerPhone: '', notes: '', currency: 'INR', exchangeRate: 1, priceListId: '', salesPerson: '' };

  priceListOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— No price list (use default prices) —' },
    ...this.priceLists().filter(pl => pl.isActive).map(pl => ({ value: pl.id, label: pl.name })),
  ]);

  customerOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Type manually or pick a customer —' },
    ...this.customers().filter(c => c.isActive).map(c => ({ value: c.id, label: c.name })),
  ]);

  productOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select product' },
    ...this.products().filter(p => p.isActive).map(p => ({
      value: p.id,
      label: `${p.name} (${p.currentStock} ${p.unit} · ${this.orgCurrency.symbol()}${p.unitPrice})`,
    })),
  ]);

  readonly taxRateOptions: SelectOption[] = [
    { value: '0', label: 'No Tax (0%)' },
    { value: '5', label: 'GST 5%' },
    { value: '12', label: 'GST 12%' },
    { value: '18', label: 'GST 18%' },
    { value: '28', label: 'GST 28%' },
  ];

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

  formLines: { productId: string; productName: string; qty: number; unitPrice: number; taxRate: string }[] = [];

  filteredOrders = computed(() => {
    const q = this.search().toLowerCase();
    return this.orders().filter(o =>
      !q || o.soNumber.toLowerCase().includes(q) || o.customerName.toLowerCase().includes(q)
    );
  });

  draftCount = computed(() => this.orders().filter(o => o.status === 'Draft').length);
  pendingApprovalCount = computed(() => this.orders().filter(o => o.status === 'PendingApproval').length);
  confirmedCount = computed(() => this.orders().filter(o => o.status === 'Confirmed').length);
  fulfilledCount = computed(() => this.orders().filter(o => o.status === 'Fulfilled').length);
  totalRevenue = computed(() => this.orders()
    .filter(o => o.status === 'Fulfilled')
    .reduce((s, o) => s + this.orderTotal(o), 0));

  statusTone(status: string): BadgeTone {
    return ({ Draft: 'neutral', PendingApproval: 'warning', Confirmed: 'primary', Fulfilled: 'success', Cancelled: 'danger' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  private parseTaxRate(t: string): number { return parseFloat(t) || 0; }
  formLineTax(l: { qty: number; unitPrice: number; taxRate: string }) { return l.qty * l.unitPrice * this.parseTaxRate(l.taxRate) / 100; }
  formLineTotal(l: { qty: number; unitPrice: number; taxRate: string }) { return l.qty * l.unitPrice + this.formLineTax(l); }
  formSubtotal() { return this.formLines.reduce((s, l) => s + l.qty * l.unitPrice, 0); }
  formTax() { return this.formLines.reduce((s, l) => s + this.formLineTax(l), 0); }
  formTotal() { return this.formSubtotal() + this.formTax(); }

  orderSubtotal(o: SalesOrder) { return o.lines.reduce((s, l) => s + l.qty * l.unitPrice, 0); }
  orderTax(o: SalesOrder) { return o.lines.reduce((s, l) => s + l.qty * l.unitPrice * l.taxRatePercent / 100, 0); }
  orderTotal(o: SalesOrder) { return this.orderSubtotal(o) + this.orderTax(o); }
  lineTotal(line: typeof this.formLines[0]) { return line.qty * line.unitPrice; }

  async ngOnInit() {
    const [, customers, products, priceLists, profile] = await Promise.all([
      this.load(),
      this.service.getCustomers(),
      this.inventoryService.getAll(),
      this.service.getPriceLists(),
      this.accountSvc.getProfile().catch(() => null),
    ]);
    this.customers.set(customers);
    this.products.set(products);
    this.priceLists.set(priceLists);
    if (profile) this.currentUserName.set(`${profile.firstName} ${profile.lastName}`.trim());

    const qp = this.route.snapshot.queryParamMap;
    if (qp.get('createForCrm') === '1') {
      this.form.customerName = qp.get('customerName') ?? '';
      this.form.customerEmail = qp.get('customerEmail') ?? '';
      this.form.customerPhone = qp.get('customerPhone') ?? '';
      this.form.notes = qp.get('opportunityTitle') ? `From CRM opportunity: ${qp.get('opportunityTitle')}` : '';
      this.form.salesPerson = this.currentUserName();
      this.formLines = [{ productId: '', productName: qp.get('opportunityTitle') ?? '', qty: 1, unitPrice: Number(qp.get('estimatedValue') ?? 0), taxRate: '0' }];
      this.modalError.set('');
      this.showModal.set(true);
    }
  }

  private async load() {
    this.loading.set(true);
    try {
      const [orders] = await Promise.all([
        this.service.getOrders(),
        this.workflowsSvc.getPendingEntityIds('SalesOrder').then(ids => this.pendingWorkflowIds.set(new Set(ids))).catch(() => {}),
      ]);
      this.orders.set(orders);
    } finally { this.loading.set(false); }
  }

  hasPendingWorkflow(id: string) { return this.pendingWorkflowIds().has(id); }

  workflowInstances = signal<Map<string, WorkflowInstance | null>>(new Map());

  async loadWorkflowInstance(orderId: string) {
    if (this.workflowInstances().has(orderId)) return;
    try {
      const inst = await this.workflowsSvc.getInstanceByEntity('SalesOrder', orderId);
      this.workflowInstances.update(m => { const c = new Map(m); c.set(orderId, inst); return c; });
    } catch { this.workflowInstances.update(m => { const c = new Map(m); c.set(orderId, null); return c; }); }
  }

  workflowInstance(id: string) { return this.workflowInstances().get(id) ?? null; }

  toggleExpand(id: string) {
    this.expandedId.set(this.expandedId() === id ? null : id);
    if (this.expandedId() === id) this.loadWorkflowInstance(id);
  }

  openDetail(o: SalesOrder) {
    this.selectedOrder.set(o);
    this.loadWorkflowInstance(o.id);
  }

  closeDetail() { this.selectedOrder.set(null); }

  refreshDetail(id: string) {
    const updated = this.orders().find(o => o.id === id);
    if (updated) this.selectedOrder.set(updated);
  }

  onPriceListChange(plId: string) {
    const pl = plId ? this.priceLists().find(p => p.id === plId) : null;
    for (const line of this.formLines) {
      if (!line.productId) continue;
      const plLine = pl?.lines.find(l => l.productId === line.productId);
      if (plLine) line.unitPrice = plLine.unitPrice;
    }
  }

  openAdd() {
    this.form = { customerId: '', customerName: '', customerEmail: '', customerPhone: '', notes: '', currency: 'INR', exchangeRate: 1, priceListId: '', salesPerson: this.currentUserName() };
    this.formLines = [{ productId: '', productName: '', qty: 1, unitPrice: 0, taxRate: '0' }];
    this.modalError.set('');
    this.showModal.set(true);
  }

  pickCustomer(id: string) {
    const c = this.customers().find(c => c.id === id);
    if (c) {
      this.form.customerName = c.name;
      this.form.customerEmail = c.email ?? '';
      this.form.customerPhone = c.phone ?? '';
    } else {
      this.form.customerName = '';
      this.form.customerEmail = '';
      this.form.customerPhone = '';
    }
  }

  pickProduct(i: number, productId: string) {
    const p = this.products().find(p => p.id === productId);
    if (p) {
      this.formLines[i].productName = p.name;
      // Apply price list price if a list is selected and has a line for this product
      const plId = this.form.priceListId;
      const pl = plId ? this.priceLists().find(pl => pl.id === plId) : null;
      const plLine = pl?.lines.find(l => l.productId === productId);
      this.formLines[i].unitPrice = plLine ? plLine.unitPrice : p.unitPrice;
      this.formLines[i].taxRate = String(p.taxRatePercent ?? 0);
    } else {
      this.formLines[i].productName = '';
      this.formLines[i].unitPrice = 0;
    }
  }

  closeModal() { this.showModal.set(false); }
  addLine() { this.formLines.push({ productId: '', productName: '', qty: 1, unitPrice: 0, taxRate: '0' }); }
  removeLine(i: number) { this.formLines.splice(i, 1); }

  async submit() {
    if (!this.form.customerName.trim()) { this.modalError.set('Customer name is required.'); return; }
    if (this.formLines.length === 0) { this.modalError.set('Add at least one line.'); return; }
    this.saving.set(true);
    try {
      await this.service.createOrder({
        customerName: this.form.customerName, customerEmail: this.form.customerEmail || null,
        customerPhone: this.form.customerPhone || null, notes: this.form.notes || null,
        lines: this.formLines.map(l => ({ ...l, taxRatePercent: parseFloat(l.taxRate) || 0 })),
        currency: this.form.currency || 'INR', exchangeRate: this.form.exchangeRate || 1,
        salesPerson: this.form.salesPerson.trim() || null,
      });
      await this.load(); this.closeModal();
    } catch { this.modalError.set('Failed to create order.'); } finally { this.saving.set(false); }
  }

  async action(id: string, fn: () => Promise<void>) {
    this.actingId.set(id);
    try { await fn(); await this.load(); this.refreshDetail(id); } catch { } finally { this.actingId.set(null); }
  }

  // Auto-invoice after fulfill
  autoInvoiceOrder = signal<SalesOrder | null>(null);
  autoInvoiceForm = { dueDate: '' };
  autoInvoiceSaving = signal(false);
  autoInvoiceError = signal('');

  async submitAutoInvoice(): Promise<void> {
    const order = this.autoInvoiceOrder();
    if (!order) return;
    this.autoInvoiceSaving.set(true);
    this.autoInvoiceError.set('');
    try {
      await this.service.createInvoice({
        soId: order.id,
        invoiceDate: new Date().toISOString().split('T')[0],
        dueDate: this.autoInvoiceForm.dueDate || null,
        totalAmount: this.orderTotal(order),
        notes: null,
      });
      this.toast.success(`Invoice created for ${order.soNumber}.`);
      this.autoInvoiceOrder.set(null);
    } catch { this.autoInvoiceError.set('Could not create invoice.'); }
    finally { this.autoInvoiceSaving.set(false); }
  }

  printingOrderId = signal<string | null>(null);
  proformaPrintingId = signal<string | null>(null);

  async openPrint(order: SalesOrder) {
    this.printingOrderId.set(order.id);
    try {
      const blob = await this.service.downloadSalesOrderPdf(order.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `${order.soNumber}.pdf`;
      a.click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    } catch {
      // silent
    } finally {
      this.printingOrderId.set(null);
    }
  }

  async downloadProforma(order: SalesOrder) {
    this.proformaPrintingId.set(order.id);
    try {
      const blob = await this.service.downloadProformaPdf(order.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `Proforma-${order.soNumber}.pdf`;
      a.click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    } catch {
      // silent
    } finally {
      this.proformaPrintingId.set(null);
    }
  }

  creditWarning = signal<{ orderId: string; creditLimit: number; outstanding: number; orderTotal: number } | null>(null);

  submit$ = async (id: string) => {
    this.actingId.set(id);
    try {
      await this.service.submitOrder(id, false);
      await this.load();
      this.refreshDetail(id);
    } catch (err: any) {
      const body = err?.error;
      if (body?.code === 'CREDIT_LIMIT_EXCEEDED') {
        this.creditWarning.set({ orderId: id, creditLimit: body.creditLimit, outstanding: body.outstanding, orderTotal: body.orderTotal });
      }
    } finally {
      this.actingId.set(null);
    }
  };

  async overrideAndSubmit() {
    const w = this.creditWarning();
    if (!w) return;
    this.creditWarning.set(null);
    this.actingId.set(w.orderId);
    try { await this.service.submitOrder(w.orderId, true); await this.load(); }
    catch { } finally { this.actingId.set(null); }
  }
  confirm$ = (id: string) => this.action(id, () => this.service.confirmOrder(id));
  startReject(id: string) { this.rejectingId.set(id); this.rejectReason = ''; }
  cancelReject() { this.rejectingId.set(null); this.rejectReason = ''; }
  async reject$(id: string) {
    if (!this.rejectReason.trim()) return;
    this.actingId.set(id);
    try { await this.service.rejectOrder(id, this.rejectReason); await this.load(); this.refreshDetail(id); }
    catch { } finally { this.actingId.set(null); this.rejectingId.set(null); this.rejectReason = ''; }
  }
  // Partial fulfill
  partialFulfillOrder = signal<SalesOrder | null>(null);
  partialFulfillLines: { lineId: string; productName: string; orderedQty: number; fulfilledQty: number }[] = [];
  partialFulfillSaving = signal(false);

  openPartialFulfill(o: SalesOrder) {
    this.partialFulfillOrder.set(o);
    this.partialFulfillLines = o.lines.map(l => ({ lineId: l.id, productName: l.productName, orderedQty: l.qty, fulfilledQty: l.qty }));
  }

  async submitPartialFulfill() {
    const o = this.partialFulfillOrder();
    if (!o) return;
    this.partialFulfillSaving.set(true);
    try {
      await this.service.partialFulfillOrder(o.id, this.partialFulfillLines.map(l => ({ lineId: l.lineId, fulfilledQty: l.fulfilledQty })));
      await this.load();
      this.partialFulfillOrder.set(null);
      this.refreshDetail(o.id);
      const updated = this.orders().find(x => x.id === o.id);
      if (updated && updated.status === 'Fulfilled') {
        this.autoInvoiceForm = { dueDate: '' };
        this.autoInvoiceError.set('');
        this.autoInvoiceOrder.set(updated);
      }
    } catch { } finally { this.partialFulfillSaving.set(false); }
  }

  fulfill$ = async (id: string) => {
    const order = this.orders().find(o => o.id === id) ?? null;
    await this.action(id, () => this.service.fulfillOrder(id));
    if (order) {
      this.autoInvoiceForm = { dueDate: '' };
      this.autoInvoiceError.set('');
      this.autoInvoiceOrder.set({ ...order, status: 'Fulfilled' });
    }
  };
  cancel$ = (id: string) => this.action(id, () => this.service.cancelOrder(id));

  exportCsv(): void {
    const rows = this.filteredOrders();
    const header = ['SO Number', 'Customer', 'Email', 'Status', 'Order Date', 'Lines', `Total (${this.orgCurrency.symbol()})`];
    const lines = rows.map(o => [
      o.soNumber, o.customerName, o.customerEmail ?? '', o.status, o.orderDate,
      o.lines.length.toString(), this.orderTotal(o).toFixed(2),
    ].map(v => `"${String(v).replace(/"/g, '""')}"`).join(','));
    const csv = [header.join(','), ...lines].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = 'sales-orders.csv'; a.click();
    URL.revokeObjectURL(url);
  }

  async downloadPdf(order: SalesOrder) {
    try {
      const blob = await this.service.downloadSalesOrderPdf(order.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = `${order.soNumber}.pdf`; a.click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    } catch { this.toast.error('Could not download PDF.'); }
  }
}
