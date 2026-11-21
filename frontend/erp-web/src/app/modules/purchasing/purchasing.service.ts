import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface Supplier {
  id: string;
  name: string;
  email: string | null;
  phone: string | null;
  contactPerson: string | null;
  address: string | null;
  averageRating: number | null;
  ratingCount: number;
}

export interface SupplierRating {
  id: string;
  supplierId: string;
  supplierName: string;
  grnId: string | null;
  grnNumber: string;
  score: number;
  comment: string | null;
  ratedAt: string;
}
export interface CreateSupplierRatingRequest { supplierId: string; supplierName: string; grnId: string | null; grnNumber: string; score: number; comment: string | null; }

export interface PaymentSchedule {
  id: string;
  invoiceId: string | null;
  invoiceNumber: string;
  supplierId: string;
  supplierName: string;
  scheduledDate: string;
  amount: number;
  status: string;
  notes: string | null;
  createdAt: string;
}
export interface CreatePaymentScheduleRequest { invoiceId: string | null; invoiceNumber: string; supplierId: string; supplierName: string; scheduledDate: string; amount: number; notes: string | null; }

export interface PurchaseBudget { id: string; year: number; month: number; budgetAmount: number; notes: string | null; }
export interface PurchaseBudgetActual { month: number; monthName: string; budgetAmount: number; actualAmount: number; variance: number; }
export interface PurchaseBudgetSummary { year: number; months: PurchaseBudgetActual[]; totalBudget: number; totalActual: number; }
export interface CreatePurchaseBudgetRequest { year: number; month: number; budgetAmount: number; notes: string | null; }

export interface PoLine {
  id: string;
  productId: string;
  productName: string;
  orderedQty: number;
  receivedQty: number;
  unitPrice: number;
  taxRatePercent: number;
}

export interface PurchaseOrder {
  id: string;
  poNumber: string;
  supplierId: string;
  supplierName: string;
  status: string;
  orderDate: string;
  expectedDate: string | null;
  notes: string | null;
  lines: PoLine[];
  currency: string;
  exchangeRate: number;
  acknowledgedAt: string | null;
  acknowledgementNote: string | null;
}

export interface CreateSupplierRequest { name: string; email: string | null; phone: string | null; contactPerson: string | null; address: string | null; }
export interface UpdateSupplierRequest { name: string; email: string | null; phone: string | null; contactPerson: string | null; address: string | null; }
export interface CreatePoLineRequest { productId: string; productName: string; orderedQty: number; unitPrice: number; taxRatePercent?: number; }
export interface CreatePurchaseOrderRequest { supplierId: string; supplierName: string; expectedDate: string | null; notes: string | null; lines: CreatePoLineRequest[]; currency: string; exchangeRate: number; }

export interface SupplierInvoice {
  id: string;
  poId: string;
  poNumber: string;
  supplierId: string;
  supplierName: string;
  invoiceNumber: string;
  invoiceDate: string;
  dueDate: string | null;
  totalAmount: number;
  amountPaid: number;
  status: string;
  notes: string | null;
  attachmentFileName: string | null;
  subTotal?: number;
  taxAmount?: number;
  cgstAmount?: number;
  sgstAmount?: number;
  igstAmount?: number;
  paymentTerms?: string | null;
}
export interface CreateSupplierInvoiceRequest { poId: string; invoiceNumber: string; invoiceDate: string; dueDate: string | null; totalAmount: number; notes: string | null; paymentTerms?: string | null; }
export interface RecordPaymentRequest { amount: number; }

export interface PurchaseRfqLine {
  id: string;
  productId: string;
  productName: string;
  qty: number;
  unitPrice: number | null;
}
export interface PurchaseRfq {
  id: string;
  rfqNumber: string;
  supplierId: string;
  supplierName: string;
  rfqDate: string;
  expiryDate: string | null;
  status: string;
  notes: string | null;
  lines: PurchaseRfqLine[];
}
export interface CreateRfqLineRequest { productId: string; productName: string; qty: number; }
export interface CreateRfqRequest { supplierId: string; supplierName: string; expiryDate: string | null; notes: string | null; lines: CreateRfqLineRequest[]; }

export interface GrnLine {
  id: string;
  poLineId: string;
  productId: string;
  productName: string;
  receivedQty: number;
  unitPrice: number;
  lineTotal: number;
}

export interface Grn {
  id: string;
  grnNumber: string;
  purchaseOrderId: string;
  poNumber: string;
  supplierId: string;
  supplierName: string;
  receivedDate: string;
  status: string;
  notes: string | null;
  lines: GrnLine[];
  totalValue: number;
}

export interface CreateGrnLineRequest { poLineId: string; productId: string; productName: string; receivedQty: number; unitPrice: number; }
export interface CreateGrnRequest { purchaseOrderId: string; receivedDate: string | null; notes: string | null; lines: CreateGrnLineRequest[]; }

export interface ThreeWayMatch {
  poNumber: string;
  poValue: number;
  grnValue: number;
  invoiceValue: number;
  isMatched: boolean;
  variance: number;
}
export interface ApAgingBucket { bucket: string; count: number; totalOutstanding: number; }
export interface ApAging { asOf: string; buckets: ApAgingBucket[]; grandTotal: number; }

@Injectable({ providedIn: 'root' })
export class PurchasingService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/purchasing`;

  getSuppliers(): Promise<Supplier[]> { return firstValueFrom(this.http.get<Supplier[]>(`${this.base}/suppliers`)); }
  createSupplier(r: CreateSupplierRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/suppliers`, r)); }
  updateSupplier(id: string, r: UpdateSupplierRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/suppliers/${id}`, r)); }
  deleteSupplier(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/suppliers/${id}`)); }

  getOrders(): Promise<PurchaseOrder[]> { return firstValueFrom(this.http.get<PurchaseOrder[]>(`${this.base}/orders`)); }
  getOrder(id: string): Promise<PurchaseOrder> { return firstValueFrom(this.http.get<PurchaseOrder>(`${this.base}/orders/${id}`)); }
  createOrder(r: CreatePurchaseOrderRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/orders`, r)); }
  submitOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/submit`, {})); }
  approveOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/approve`, {})); }
  receiveOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/receive`, {})); }
  cancelOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/cancel`, {})); }
  downloadPurchaseOrderPdf(id: string): Promise<Blob> { return firstValueFrom(this.http.get(`${this.base}/orders/${id}/pdf`, { responseType: 'blob' })); }
  emailPurchaseOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/email`, {})); }

  getInvoices(): Promise<SupplierInvoice[]> { return firstValueFrom(this.http.get<SupplierInvoice[]>(`${this.base}/invoices`)); }
  createInvoice(r: CreateSupplierInvoiceRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/invoices`, r)); }
  recordPayment(id: string, r: RecordPaymentRequest): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/invoices/${id}/pay`, r)); }
  uploadInvoiceAttachment(id: string, file: File): Promise<void> {
    const fd = new FormData(); fd.append('file', file);
    return firstValueFrom(this.http.post<void>(`${this.base}/invoices/${id}/attachment`, fd));
  }
  downloadInvoiceAttachment(id: string): Promise<Blob> { return firstValueFrom(this.http.get(`${this.base}/invoices/${id}/attachment`, { responseType: 'blob' })); }

  getRfqs(): Promise<PurchaseRfq[]> { return firstValueFrom(this.http.get<PurchaseRfq[]>(`${this.base}/rfqs`)); }
  getRfq(id: string): Promise<PurchaseRfq> { return firstValueFrom(this.http.get<PurchaseRfq>(`${this.base}/rfqs/${id}`)); }
  createRfq(r: CreateRfqRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/rfqs`, r)); }
  sendRfq(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/rfqs/${id}/send`, {})); }
  markRfqReceived(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/rfqs/${id}/receive`, {})); }
  convertRfqToOrder(id: string): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/rfqs/${id}/convert`, {})); }
  cancelRfq(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/rfqs/${id}/cancel`, {})); }

  getGrns(): Promise<Grn[]> { return firstValueFrom(this.http.get<Grn[]>(`${this.base}/grns`)); }
  getGrn(id: string): Promise<Grn> { return firstValueFrom(this.http.get<Grn>(`${this.base}/grns/${id}`)); }
  createGrn(r: CreateGrnRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/grns`, r)); }
  confirmGrn(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/grns/${id}/confirm`, {})); }
  getThreeWayMatch(poId: string): Promise<ThreeWayMatch> { return firstValueFrom(this.http.get<ThreeWayMatch>(`${this.base}/orders/${poId}/match`)); }
  getApAging(): Promise<ApAging> { return firstValueFrom(this.http.get<ApAging>(`${this.base}/reports/ap-aging`)); }

  // Supplier ratings
  getSupplierRatings(supplierId: string): Promise<SupplierRating[]> { return firstValueFrom(this.http.get<SupplierRating[]>(`${this.base}/suppliers/${supplierId}/ratings`)); }
  rateSupplier(supplierId: string, r: Omit<CreateSupplierRatingRequest, 'supplierId'>): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/suppliers/${supplierId}/ratings`, { supplierId, ...r })); }

  // Payment schedules
  getPaymentSchedules(): Promise<PaymentSchedule[]> { return firstValueFrom(this.http.get<PaymentSchedule[]>(`${this.base}/payment-schedules`)); }
  createPaymentSchedule(r: CreatePaymentScheduleRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/payment-schedules`, r)); }
  markSchedulePaid(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/payment-schedules/${id}/pay`, {})); }
  cancelPaymentSchedule(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/payment-schedules/${id}/cancel`, {})); }

  // Purchase budgets
  getBudgets(year: number): Promise<PurchaseBudget[]> { return firstValueFrom(this.http.get<PurchaseBudget[]>(`${this.base}/budgets?year=${year}`)); }
  getBudgetSummary(year: number): Promise<PurchaseBudgetSummary> { return firstValueFrom(this.http.get<PurchaseBudgetSummary>(`${this.base}/budgets/summary?year=${year}`)); }
  createBudget(r: CreatePurchaseBudgetRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/budgets`, r)); }
  updateBudget(id: string, amount: number, notes: string | null): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/budgets/${id}`, { amount, notes })); }
  deleteBudget(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/budgets/${id}`)); }

  // PO acknowledgement
  acknowledgePo(id: string, note: string | null): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/acknowledge`, { note })); }

  getDebitNotes(): Promise<DebitNote[]> { return firstValueFrom(this.http.get<DebitNote[]>(`${this.base}/debit-notes`)); }
  createDebitNote(r: CreateDebitNoteRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/debit-notes`, r)); }
  approveDebitNote(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/debit-notes/${id}/approve`, {})); }

  getRequisitions(): Promise<RequisitionDto[]> { return firstValueFrom(this.http.get<RequisitionDto[]>(`${this.base}/requisitions`)); }
  getRequisition(id: string): Promise<RequisitionDto> { return firstValueFrom(this.http.get<RequisitionDto>(`${this.base}/requisitions/${id}`)); }
  createRequisition(r: CreateRequisitionRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/requisitions`, r)); }
  submitRequisition(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/requisitions/${id}/submit`, {})); }
  approveRequisition(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/requisitions/${id}/approve`, {})); }
  rejectRequisition(id: string, reason: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/requisitions/${id}/reject`, { reason })); }
  convertRequisitionToPo(id: string): Promise<{ poId: string }> { return firstValueFrom(this.http.post<{ poId: string }>(`${this.base}/requisitions/${id}/convert`, {})); }
}

export interface DebitNote {
  id: string;
  debitNoteNumber: string;
  invoiceId: string | null;
  invoiceNumber: string | null;
  supplierName: string;
  debitNoteDate: string;
  amount: number;
  reason: string;
  status: string;
  createdAt: string;
}
export interface CreateDebitNoteRequest { invoiceId: string | null; supplierName: string; debitNoteDate: string; amount: number; reason: string; }

export interface RequisitionLineDto { id: string; productId: string | null; productName: string; qty: number; estimatedUnitPrice: number; notes: string | null; }
export interface RequisitionDto { id: string; reqNumber: string; requestedBy: string; department: string; requestDate: string; status: string; notes: string | null; rejectionReason: string | null; totalEstimated: number; createdAt: string; lines: RequisitionLineDto[]; }
export interface CreateRequisitionLineRequest { productId: string | null; productName: string; qty: number; estimatedUnitPrice: number; notes: string | null; }
export interface CreateRequisitionRequest { requestedBy: string; department: string; notes: string | null; lines: CreateRequisitionLineRequest[]; }
