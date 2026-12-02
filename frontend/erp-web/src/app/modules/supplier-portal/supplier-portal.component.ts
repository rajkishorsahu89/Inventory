import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { SupplierAuthService } from './supplier-auth.service';
import { SupplierPortalService, SupplierMe, SupplierPo, SupplierInvoice, SupplierDocument, SupplierRfq } from './supplier-portal.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-supplier-portal',
  standalone: true,
  imports: [FormsModule, DatePipe, CurrencyPipe, BadgeComponent, ButtonComponent, IconComponent, InputComponent, SelectComponent, SkeletonComponent, StatCardComponent, OrgCurrencyPipe],
  templateUrl: './supplier-portal.component.html',
})
export class SupplierPortalComponent implements OnInit {
  private readonly service = inject(SupplierPortalService);
  readonly orgCurrency = inject(OrgCurrencyService);
  readonly auth = inject(SupplierAuthService);
  private readonly router = inject(Router);

  readonly currentYear = new Date().getFullYear();
  me = signal<SupplierMe | null>(null);
  pos = signal<SupplierPo[]>([]);
  invoices = signal<SupplierInvoice[]>([]);
  documents = signal<SupplierDocument[]>([]);
  rfqs = signal<SupplierRfq[]>([]);
  loading = signal(true);
  activeTab = signal<'orders' | 'invoices' | 'delivery' | 'documents' | 'rfqs'>('orders');
  expandedPoId = signal<string | null>(null);

  showInvoiceForm = signal(false);
  invoiceSaving = signal(false);
  invoiceSuccess = signal(false);
  invoiceError = signal('');
  invoiceForm = { poId: '', invoiceNumber: '', invoiceDate: '', dueDate: '', totalAmount: 0, notes: '' };
  invoiceAttachment: File | null = null;
  invoiceAttachmentName = signal('');

  poOptions = computed<SelectOption[]>(() =>
    this.pos().map(po => ({ value: po.id, label: `${po.poNumber} — ${this.orgCurrency.symbol()}${po.totalAmount.toLocaleString('en-IN')}` })));

  openPoCount = computed(() => this.pos().filter(po => po.status !== 'Cancelled' && po.status !== 'Closed').length);
  pendingInvoiceCount = computed(() => this.invoices().filter(i => i.status !== 'Paid').length);
  totalOutstanding = computed(() => this.invoices().reduce((s, i) => s + i.outstanding, 0));
  totalPosValue = computed(() => this.pos().reduce((s, po) => s + po.totalAmount, 0));

  // PO acknowledge
  acknowledgingPoId = signal<string | null>(null);
  acknowledgeNote = '';

  // Delivery notification
  deliveryPoId = signal<string | null>(null);
  deliveryForm: { deliveredDate: string; notes: string; lines: { poLineId: string; productName: string; deliveredQty: number }[] } = { deliveredDate: '', notes: '', lines: [] };
  deliverySaving = signal(false);
  deliverySuccess = signal('');
  deliveryError = signal('');

  // Document upload
  docForm = { documentType: 'QualityCertificate', description: '', poId: '' };
  docFile: File | null = null;
  docSaving = signal(false);
  docSuccess = signal(false);
  docError = signal('');
  readonly docTypeOptions = [
    { value: 'QualityCertificate', label: 'Quality Certificate' },
    { value: 'TestReport', label: 'Test Report' },
    { value: 'PackingList', label: 'Packing List' },
    { value: 'Other', label: 'Other' },
  ];

  // RFQ response
  respondingRfqId = signal<string | null>(null);
  rfqResponseNotes = '';
  rfqLinePrices: Record<string, number> = {};
  rfqSaving = signal(false);
  rfqSuccess = signal('');
  rfqError = signal('');

  async ngOnInit(): Promise<void> {
    try {
      const [me, pos, invoices, documents, rfqs] = await Promise.all([
        this.service.getMe(),
        this.service.getPurchaseOrders(),
        this.service.getInvoices(),
        this.service.getDocuments(),
        this.service.getRfqs(),
      ]);
      this.me.set(me);
      this.auth.setOrgLogo(me.orgLogoUrl ?? null);
      this.pos.set(pos);
      this.invoices.set(invoices);
      this.documents.set(documents);
      this.rfqs.set(rfqs);
    } catch {
      // Token may be expired — redirect to login
      this.auth.logout();
      await this.router.navigate(['/']);
    } finally {
      this.loading.set(false);
    }
  }

  togglePo(id: string): void {
    this.expandedPoId.set(this.expandedPoId() === id ? null : id);
  }

  poTone(status: string): BadgeTone {
    if (status === 'Received') return 'success';
    if (status === 'Submitted') return 'primary';
    if (status === 'Cancelled') return 'neutral';
    return 'warning';
  }

  invoiceTone(status: string): BadgeTone {
    if (status === 'Paid') return 'success';
    if (status === 'PartiallyPaid') return 'warning';
    return 'danger';
  }

  async submitInvoice(): Promise<void> {
    if (!this.invoiceForm.poId) { this.invoiceError.set('Select a purchase order.'); return; }
    if (!this.invoiceForm.invoiceNumber.trim()) { this.invoiceError.set('Invoice number is required.'); return; }
    if (!this.invoiceForm.invoiceDate) { this.invoiceError.set('Invoice date is required.'); return; }
    if (!this.invoiceForm.totalAmount || this.invoiceForm.totalAmount <= 0) { this.invoiceError.set('Total amount must be greater than zero.'); return; }
    this.invoiceSaving.set(true);
    this.invoiceError.set('');
    try {
      await this.service.submitInvoice({
        poId: this.invoiceForm.poId,
        invoiceNumber: this.invoiceForm.invoiceNumber,
        invoiceDate: this.invoiceForm.invoiceDate,
        dueDate: this.invoiceForm.dueDate || null,
        totalAmount: this.invoiceForm.totalAmount,
        notes: this.invoiceForm.notes || null,
        attachment: this.invoiceAttachment,
      });
      const invoices = await this.service.getInvoices();
      this.invoices.set(invoices);
      this.invoiceSuccess.set(true);
      this.invoiceForm = { poId: '', invoiceNumber: '', invoiceDate: '', dueDate: '', totalAmount: 0, notes: '' };
      this.invoiceAttachment = null;
      this.invoiceAttachmentName.set('');
      this.showInvoiceForm.set(false);
    } catch {
      this.invoiceError.set('Could not submit invoice. Please try again.');
    } finally {
      this.invoiceSaving.set(false);
    }
  }

  async acknowledgePo(poId: string): Promise<void> {
    this.acknowledgingPoId.set(poId);
    try {
      await this.service.acknowledgePo(poId, this.acknowledgeNote || null);
      const pos = await this.service.getPurchaseOrders();
      this.pos.set(pos);
      this.acknowledgeNote = '';
    } finally {
      this.acknowledgingPoId.set(null);
    }
  }

  startDelivery(po: SupplierPo): void {
    this.deliveryPoId.set(po.id);
    this.deliveryForm = {
      deliveredDate: new Date().toISOString().slice(0, 10),
      notes: '',
      lines: po.lines.map(l => ({ poLineId: l.id, productName: l.productName, deliveredQty: l.orderedQty - l.receivedQty })),
    };
    this.deliverySuccess.set('');
    this.deliveryError.set('');
  }

  cancelDelivery(): void {
    this.deliveryPoId.set(null);
  }

  async submitDelivery(): Promise<void> {
    const poId = this.deliveryPoId();
    if (!poId) return;
    this.deliverySaving.set(true);
    this.deliveryError.set('');
    try {
      const result = await this.service.submitDeliveryNotification(poId, {
        deliveredDate: this.deliveryForm.deliveredDate || null,
        notes: this.deliveryForm.notes || null,
        lines: this.deliveryForm.lines.filter(l => l.deliveredQty > 0),
      });
      this.deliverySuccess.set(`Delivery notification ${result.grnNumber} submitted.`);
      this.deliveryPoId.set(null);
      const pos = await this.service.getPurchaseOrders();
      this.pos.set(pos);
    } catch {
      this.deliveryError.set('Could not submit delivery notification. Please try again.');
    } finally {
      this.deliverySaving.set(false);
    }
  }

  onInvoiceFileChange(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.invoiceAttachment = input.files?.[0] ?? null;
    this.invoiceAttachmentName.set(this.invoiceAttachment?.name ?? '');
  }

  onDocFileChange(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.docFile = input.files?.[0] ?? null;
  }

  async uploadDocument(): Promise<void> {
    if (!this.docFile) { this.docError.set('Please select a file.'); return; }
    this.docSaving.set(true);
    this.docError.set('');
    try {
      const fd = new FormData();
      fd.append('documentType', this.docForm.documentType);
      fd.append('description', this.docForm.description);
      if (this.docForm.poId) fd.append('poId', this.docForm.poId);
      fd.append('file', this.docFile);
      const doc = await this.service.uploadDocument(fd);
      this.documents.update(d => [doc, ...d]);
      this.docSuccess.set(true);
      this.docForm = { documentType: 'QualityCertificate', description: '', poId: '' };
      this.docFile = null;
    } catch {
      this.docError.set('Upload failed. Please try again.');
    } finally {
      this.docSaving.set(false);
    }
  }

  startRfqResponse(rfq: SupplierRfq): void {
    this.respondingRfqId.set(rfq.id);
    this.rfqResponseNotes = '';
    this.rfqLinePrices = {};
    rfq.lines.forEach(l => { this.rfqLinePrices[l.id] = l.unitPrice ?? 0; });
    this.rfqSuccess.set('');
    this.rfqError.set('');
  }

  cancelRfqResponse(): void {
    this.respondingRfqId.set(null);
  }

  async submitRfqResponse(): Promise<void> {
    const rfqId = this.respondingRfqId();
    if (!rfqId) return;
    this.rfqSaving.set(true);
    this.rfqError.set('');
    try {
      await this.service.respondToRfq(rfqId, {
        notes: this.rfqResponseNotes || null,
        lines: Object.entries(this.rfqLinePrices).map(([lineId, quotedPrice]) => ({ lineId, quotedPrice })),
      });
      this.rfqSuccess.set('Quote submitted successfully.');
      this.respondingRfqId.set(null);
      const rfqs = await this.service.getRfqs();
      this.rfqs.set(rfqs);
    } catch {
      this.rfqError.set('Could not submit quote. Please try again.');
    } finally {
      this.rfqSaving.set(false);
    }
  }

  rfqTone(status: string): BadgeTone {
    if (status === 'Received') return 'success';
    if (status === 'Sent') return 'primary';
    if (status === 'Cancelled') return 'neutral';
    return 'warning';
  }

  docTypLabel(type: string): string {
    return this.docTypeOptions.find(o => o.value === type)?.label ?? type;
  }

  signOut(): void {
    this.auth.logout();
    this.router.navigate(['/supplier-portal']);
  }
}
