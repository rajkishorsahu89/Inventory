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
import { SalesService, Delivery, SalesOrder, CreateDeliveryLineRequest } from './sales.service';

@Component({
  selector: 'app-sales-delivery',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent,
    TableToolbarComponent, ButtonComponent, InputComponent, SelectComponent,
    BadgeComponent, SkeletonComponent, ModalComponent, IconComponent],
  templateUrl: './sales-delivery.component.html',
})
export class SalesDeliveryComponent implements OnInit {
  private readonly service = inject(SalesService);

  deliveries = signal<Delivery[]>([]);
  fulfilledOrders = signal<SalesOrder[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  showModal = signal(false);
  showDispatchModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  form = { soId: '', scheduledDate: '', deliveryAddress: '', trackingNumber: '', notes: '' };
  dispatchForm = { trackingNumber: '' };
  dispatchingId = signal<string | null>(null);
  selectedOrder = signal<SalesOrder | null>(null);
  deliveryLines: { soLineId: string; productId: string; productName: string; orderedQty: number; deliveredQty: number; }[] = [];

  soOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select fulfilled SO —' },
    ...this.fulfilledOrders().map(o => ({ value: o.id, label: `${o.soNumber} · ${o.customerName}` })),
  ]);

  isPartialDelivery = computed(() => this.deliveryLines.some(l => l.deliveredQty < l.orderedQty));
  backorderCount = computed(() => this.deliveryLines.filter(l => l.deliveredQty < l.orderedQty).reduce((s, l) => s + (l.orderedQty - l.deliveredQty), 0));

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.deliveries().filter(d =>
      !q || d.deliveryNumber.toLowerCase().includes(q) ||
      d.customerName.toLowerCase().includes(q) ||
      d.soNumber.toLowerCase().includes(q)
    );
  });

  pendingCount = computed(() => this.deliveries().filter(d => d.status === 'Pending').length);
  dispatchedCount = computed(() => this.deliveries().filter(d => d.status === 'Dispatched').length);
  deliveredCount = computed(() => this.deliveries().filter(d => d.status === 'Delivered').length);

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [deliveries, orders] = await Promise.all([
        this.service.getDeliveries(),
        this.service.getOrders(),
      ]);
      this.deliveries.set(deliveries);
      this.fulfilledOrders.set(orders.filter(o => o.status === 'Confirmed' || o.status === 'Fulfilled'));
    } finally { this.loading.set(false); }
  }

  openModal() {
    this.form = { soId: '', scheduledDate: new Date().toISOString().split('T')[0], deliveryAddress: '', trackingNumber: '', notes: '' };
    this.deliveryLines = [];
    this.selectedOrder.set(null);
    this.modalError.set('');
    this.showModal.set(true);
  }

  onSoChange(soId: string): void {
    const order = this.fulfilledOrders().find(o => o.id === soId) ?? null;
    this.selectedOrder.set(order);
    this.deliveryLines = (order?.lines ?? []).map(l => ({
      soLineId: l.id,
      productId: l.productId,
      productName: l.productName,
      orderedQty: l.qty,
      deliveredQty: l.qty,
    }));
  }

  async save() {
    if (!this.form.soId || !this.form.scheduledDate) { this.modalError.set('SO and scheduled date are required.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      const lines: CreateDeliveryLineRequest[] = this.deliveryLines.map(l => ({
        soLineId: l.soLineId,
        productId: l.productId,
        productName: l.productName,
        orderedQty: l.orderedQty,
        deliveredQty: Math.min(l.deliveredQty, l.orderedQty),
      }));
      await this.service.createDelivery({
        soId: this.form.soId,
        scheduledDate: this.form.scheduledDate,
        deliveryAddress: this.form.deliveryAddress || null,
        trackingNumber: this.form.trackingNumber || null,
        notes: this.form.notes || null,
        lines: lines.length > 0 ? lines : null,
      });
      this.deliveries.set(await this.service.getDeliveries());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create delivery.'); }
    finally { this.saving.set(false); }
  }

  openDispatch(d: Delivery) {
    this.dispatchingId.set(d.id);
    this.dispatchForm = { trackingNumber: d.trackingNumber ?? '' };
    this.modalError.set('');
    this.showDispatchModal.set(true);
  }

  async dispatch() {
    const id = this.dispatchingId();
    if (!id) return;
    this.saving.set(true);
    try {
      await this.service.dispatchDelivery(id, { trackingNumber: this.dispatchForm.trackingNumber || null });
      this.deliveries.set(await this.service.getDeliveries());
      this.showDispatchModal.set(false);
    } catch { this.modalError.set('Failed to dispatch.'); }
    finally { this.saving.set(false); }
  }

  async deliver(id: string) {
    this.actingId.set(id);
    try {
      await this.service.deliverDelivery(id);
      this.deliveries.set(await this.service.getDeliveries());
    } finally { this.actingId.set(null); }
  }

  async cancel(id: string) {
    this.actingId.set(id);
    try {
      await this.service.cancelDelivery(id);
      this.deliveries.set(await this.service.getDeliveries());
    } finally { this.actingId.set(null); }
  }

  downloadingId = signal<string | null>(null);

  async downloadNote(d: Delivery) {
    this.downloadingId.set(d.id);
    try {
      const blob = await this.service.downloadDeliveryNotePdf(d.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = `${d.deliveryNumber}.pdf`; a.click();
      URL.revokeObjectURL(url);
    } finally { this.downloadingId.set(null); }
  }

  statusTone(s: string): BadgeTone {
    if (s === 'Delivered') return 'success';
    if (s === 'Dispatched') return 'primary';
    if (s === 'Cancelled') return 'danger';
    return 'neutral';
  }
}
