import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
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
import { SalesService, SalesReturn, SalesOrder } from './sales.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-sales-returns',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, TableToolbarComponent, ButtonComponent,
    InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent,
    EmptyStateComponent, IconComponent, OrgCurrencyPipe],
  templateUrl: './sales-returns.component.html',
})
export class SalesReturnsComponent implements OnInit {
  private readonly service = inject(SalesService);
  private readonly inventoryService = inject(InventoryService);
  private readonly toast = inject(ToastService);

  returns = signal<SalesReturn[]>([]);
  orders = signal<SalesOrder[]>([]);
  products = signal<Product[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');
  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  confirmReceiveId = signal<string | null>(null);

  form = { soId: '', customerName: '', reason: '', notes: '' };
  formLines: { productId: string; productName: string; qty: number; unitPrice: number }[] = [];

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.returns().filter(r =>
      !q || r.returnNumber.toLowerCase().includes(q) ||
      r.customerName.toLowerCase().includes(q) ||
      r.reason.toLowerCase().includes(q)
    );
  });

  orderOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Direct return (no linked order) —' },
    ...this.orders().map(o => ({ value: o.id, label: `${o.soNumber} — ${o.customerName}` })),
  ]);

  productOptions = computed<SelectOption[]>(() =>
    this.products().map(p => ({ value: p.id, label: p.name }))
  );

  async ngOnInit() {
    const [, orders, products] = await Promise.all([
      this.load(),
      this.service.getOrders(),
      this.inventoryService.getAll(),
    ]);
    this.orders.set(orders.filter((o: SalesOrder) => o.status === 'Fulfilled' || o.status === 'PartiallyFulfilled'));
    this.products.set(products);
  }

  private async load() {
    this.loading.set(true);
    try { this.returns.set(await this.service.getReturns()); } finally { this.loading.set(false); }
  }

  toggleExpand(id: string) { this.expandedId.set(this.expandedId() === id ? null : id); }

  openCreate() {
    this.form = { soId: '', customerName: '', reason: '', notes: '' };
    this.formLines = [{ productId: '', productName: '', qty: 1, unitPrice: 0 }];
    this.modalError.set('');
    this.showModal.set(true);
  }

  pickOrder(id: string) {
    const o = this.orders().find(x => x.id === id);
    if (o) {
      this.form.customerName = o.customerName;
      this.formLines = o.lines.map(l => ({ productId: l.productId, productName: l.productName, qty: l.qty, unitPrice: l.unitPrice }));
    }
  }

  pickProduct(i: number) {
    const p = this.products().find(x => x.id === this.formLines[i].productId);
    if (p) this.formLines[i].productName = p.name;
  }

  addLine() { this.formLines.push({ productId: '', productName: '', qty: 1, unitPrice: 0 }); }
  removeLine(i: number) { this.formLines.splice(i, 1); }

  async save() {
    if (!this.form.customerName.trim()) { this.modalError.set('Customer name is required.'); return; }
    if (!this.form.reason.trim()) { this.modalError.set('Reason is required.'); return; }
    if (this.formLines.length === 0) { this.modalError.set('Add at least one return line.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.createReturn({
        salesOrderId: this.form.soId || null,
        customerName: this.form.customerName.trim(),
        reason: this.form.reason.trim(),
        notes: this.form.notes.trim() || null,
        lines: this.formLines.map(l => ({ productId: l.productId, productName: l.productName.trim(), qty: l.qty, unitPrice: l.unitPrice })),
      });
      await this.load();
      this.showModal.set(false);
      this.toast.success('Return created.');
    } catch { this.modalError.set('Could not create return.'); } finally { this.saving.set(false); }
  }

  async act(id: string, fn: () => Promise<void>) {
    this.actingId.set(id);
    try { await fn(); await this.load(); } catch { } finally { this.actingId.set(null); }
  }

  approve(id: string) { this.act(id, () => this.service.approveReturn(id)); }
  promptReceive(id: string) { this.confirmReceiveId.set(id); }
  confirmReceive() {
    const id = this.confirmReceiveId();
    if (!id) return;
    this.confirmReceiveId.set(null);
    this.act(id, () => this.service.receiveReturn(id));
  }
  cancel(id: string) { this.act(id, () => this.service.cancelReturn(id)); }

  statusTone(s: string): BadgeTone {
    return s === 'Received' ? 'success' : s === 'Approved' ? 'primary' : s === 'Cancelled' ? 'neutral' : 'warning';
  }

  returnTotal(r: SalesReturn) { return r.lines.reduce((s, l) => s + l.qty * l.unitPrice, 0); }
}
