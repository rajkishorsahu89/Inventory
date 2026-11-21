import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { CreateGrnLineRequest, Grn, PurchaseOrder, PurchasingService, ThreeWayMatch } from './purchasing.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
@Component({
  selector: 'app-purchasing-grn',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, ModalComponent, PageHeaderComponent,
    SelectComponent, SkeletonComponent, TableToolbarComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-grn.component.html',
})
export class PurchasingGrnComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  private readonly toast = inject(ToastService);

  grns = signal<Grn[]>([]);
  orders = signal<PurchaseOrder[]>([]);
  loading = signal(true);
  search = signal('');

  filteredGrns = computed(() => {
    const q = this.search().toLowerCase();
    return this.grns().filter(g =>
      !q || `${g.grnNumber} ${g.poNumber} ${g.supplierName} ${g.status}`.toLowerCase().includes(q));
  });

  // Detail / three-way match modal
  detail = signal<Grn | null>(null);
  match = signal<ThreeWayMatch | null>(null);
  loadingDetail = signal(false);
  showDetail = signal(false);
  confirmingId = signal<string | null>(null);
  confirmSaving = signal(false);

  // Supplier rating after GRN confirm
  ratingGrn = signal<Grn | null>(null);
  ratingForm = { score: 0, comment: '' };
  ratingSaving = signal(false);

  // Auto-invoice after GRN confirm
  autoInvoiceGrn = signal<Grn | null>(null);
  autoInvoiceForm = { invoiceNumber: '', invoiceDate: '', dueDate: '', notes: '' };
  autoInvoiceSaving = signal(false);
  autoInvoiceError = signal('');

  async submitRating(): Promise<void> {
    const grn = this.ratingGrn();
    if (!grn || this.ratingForm.score < 1) { this.skipRating(); return; }
    this.ratingSaving.set(true);
    try {
      await this.service.rateSupplier(grn.supplierId, {
        supplierName: grn.supplierName,
        grnId: grn.id,
        grnNumber: grn.grnNumber,
        score: this.ratingForm.score,
        comment: this.ratingForm.comment.trim() || null,
      });
    } catch { /* non-critical */ }
    finally { this.ratingSaving.set(false); }
    this.skipRating();
  }

  skipRating(): void {
    const grn = this.ratingGrn();
    this.ratingGrn.set(null);
    if (grn) this.autoInvoiceGrn.set(grn);
  }

  async submitAutoInvoice(): Promise<void> {
    const grn = this.autoInvoiceGrn();
    if (!grn) return;
    this.autoInvoiceSaving.set(true);
    this.autoInvoiceError.set('');
    try {
      await this.service.createInvoice({
        poId: grn.purchaseOrderId,
        invoiceNumber: this.autoInvoiceForm.invoiceNumber.trim() || grn.grnNumber,
        invoiceDate: this.autoInvoiceForm.invoiceDate,
        dueDate: this.autoInvoiceForm.dueDate || null,
        totalAmount: grn.totalValue,
        notes: this.autoInvoiceForm.notes.trim() || null,
      });
      this.toast.success('Supplier invoice created.');
      this.autoInvoiceGrn.set(null);
    } catch { this.autoInvoiceError.set('Could not create invoice.'); }
    finally { this.autoInvoiceSaving.set(false); }
  }

  // Create GRN modal
  showCreate = signal(false);
  createSaving = signal(false);
  createError = signal('');
  selectedOrder = signal<PurchaseOrder | null>(null);
  grnForm = { poId: '', receivedDate: '', notes: '' };
  grnLines: { poLineId: string; productId: string; productName: string; receivedQty: number; unitPrice: number; orderedQty: number; alreadyReceivedQty: number; remainingQty: number; }[] = [];

  get poOptions(): SelectOption[] {
    return [
      { value: '', label: 'Select a purchase order' },
      ...this.orders()
        .filter(o => o.status !== 'Cancelled' && o.status !== 'Received')
        .map(o => ({ value: o.id, label: `${o.poNumber} · ${o.supplierName} (${o.status})` })),
    ];
  }

  async ngOnInit(): Promise<void> {
    const [grns, orders] = await Promise.all([
      this.service.getGrns().catch(() => []),
      this.service.getOrders().catch(() => []),
    ]);
    this.grns.set(grns);
    this.orders.set(orders);
    this.loading.set(false);
  }

  async openDetail(grn: Grn): Promise<void> {
    this.showDetail.set(true);
    this.detail.set(grn);
    this.match.set(null);
    this.loadingDetail.set(true);
    try {
      this.match.set(await this.service.getThreeWayMatch(grn.purchaseOrderId));
    } catch { /* match data not available */ }
    finally { this.loadingDetail.set(false); }
  }

  closeDetail(): void {
    this.showDetail.set(false);
    this.detail.set(null);
    this.match.set(null);
    this.confirmingId.set(null);
  }

  async confirmGrn(): Promise<void> {
    const d = this.detail();
    if (!d) return;
    this.confirmSaving.set(true);
    try {
      await this.service.confirmGrn(d.id);
      this.toast.success(`GRN ${d.grnNumber} confirmed and inventory updated.`);
      const today = new Date().toISOString().split('T')[0];
      this.autoInvoiceForm = { invoiceNumber: d.grnNumber, invoiceDate: today, dueDate: '', notes: '' };
      this.closeDetail();
      this.grns.set(await this.service.getGrns());
      this.orders.set(await this.service.getOrders());
      this.ratingForm = { score: 0, comment: '' };
      this.ratingGrn.set(d); // show rating modal first
    } catch {
      this.toast.error('Could not confirm GRN.');
    } finally {
      this.confirmSaving.set(false);
    }
  }

  openCreate(): void {
    this.grnForm = { poId: '', receivedDate: new Date().toISOString().split('T')[0], notes: '' };
    this.grnLines = [];
    this.selectedOrder.set(null);
    this.createError.set('');
    this.showCreate.set(true);
  }

  onPoChange(poId: string): void {
    const order = this.orders().find(o => o.id === poId) ?? null;
    this.selectedOrder.set(order);
    this.grnLines = (order?.lines ?? []).map(l => {
      const remaining = Math.max(0, l.orderedQty - l.receivedQty);
      return {
        poLineId: l.id,
        productId: l.productId,
        productName: l.productName,
        receivedQty: remaining,
        unitPrice: l.unitPrice,
        orderedQty: l.orderedQty,
        alreadyReceivedQty: l.receivedQty,
        remainingQty: remaining,
      };
    });
  }

  async saveGrn(): Promise<void> {
    if (!this.grnForm.poId) { this.createError.set('Select a purchase order.'); return; }
    const lines: CreateGrnLineRequest[] = this.grnLines
      .filter(l => l.receivedQty > 0)
      .map(l => ({ poLineId: l.poLineId, productId: l.productId, productName: l.productName, receivedQty: l.receivedQty, unitPrice: l.unitPrice }));
    if (lines.length === 0) { this.createError.set('Enter at least one received quantity.'); return; }

    this.createSaving.set(true);
    this.createError.set('');
    try {
      await this.service.createGrn({
        purchaseOrderId: this.grnForm.poId,
        receivedDate: this.grnForm.receivedDate || null,
        notes: this.grnForm.notes.trim() || null,
        lines,
      });
      this.toast.success('GRN created. Review and confirm to update inventory.');
      this.showCreate.set(false);
      this.grns.set(await this.service.getGrns());
    } catch {
      this.createError.set('Could not create GRN.');
    } finally {
      this.createSaving.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    if (status === 'Confirmed') return 'success';
    if (status === 'PartiallyReceived') return 'warning';
    return 'neutral';
  }

  poStatusTone(status: string): BadgeTone {
    if (status === 'Received') return 'success';
    if (status === 'PartiallyReceived') return 'warning';
    if (status === 'Approved') return 'primary';
    if (status === 'Cancelled') return 'danger';
    return 'neutral';
  }

  matchTone(isMatched: boolean): BadgeTone { return isMatched ? 'success' : 'warning'; }
}
