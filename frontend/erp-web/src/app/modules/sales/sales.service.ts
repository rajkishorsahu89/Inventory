import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface SoLine {
  id: string;
  productId: string;
  productName: string;
  qty: number;
  unitPrice: number;
  taxRatePercent: number;
  fulfilledQty: number;
}

export interface SalesOrder {
  id: string;
  soNumber: string;
  customerName: string;
  customerEmail: string | null;
  customerPhone: string | null;
  status: string;
  orderDate: string;
  notes: string | null;
  lines: SoLine[];
  currency: string;
  exchangeRate: number;
  rejectionReason?: string | null;
  salesPerson?: string | null;
}

export interface CreateSoLineRequest { productId: string; productName: string; qty: number; unitPrice: number; taxRatePercent: number; }
export interface CreateSalesOrderRequest { customerName: string; customerEmail: string | null; customerPhone: string | null; notes: string | null; lines: CreateSoLineRequest[]; currency: string; exchangeRate: number; salesPerson?: string | null; }

export interface Customer {
  id: string;
  name: string;
  email: string | null;
  phone: string | null;
  contactPerson: string | null;
  address: string | null;
  isActive: boolean;
  createdAt: string;
  creditLimit?: number | null;
}
export interface CreateCustomerRequest { name: string; email: string | null; phone: string | null; contactPerson: string | null; address: string | null; creditLimit?: number | null; }
export interface UpdateCustomerRequest { name: string; email: string | null; phone: string | null; contactPerson: string | null; address: string | null; creditLimit?: number | null; }

export interface CustomerInvoice {
  id: string;
  soId: string;
  soNumber: string;
  customerName: string;
  customerEmail: string | null;
  invoiceNumber: string;
  invoiceDate: string;
  dueDate: string | null;
  totalAmount: number;
  amountPaid: number;
  status: string;
  notes: string | null;
  subTotal?: number;
  taxAmount?: number;
  cgstAmount?: number;
  sgstAmount?: number;
  igstAmount?: number;
}
export interface CreateCustomerInvoiceRequest { soId: string; invoiceDate: string; dueDate: string | null; totalAmount: number; notes: string | null; }
export interface RecordInvoicePaymentRequest { amount: number; }
export interface CustomerStatementLine { invoiceNumber: string; invoiceDate: string; dueDate: string | null; totalAmount: number; amountPaid: number; balance: number; status: string; }
export interface CustomerStatement { customerId: string; customerName: string; totalInvoiced: number; totalPaid: number; totalOutstanding: number; lines: CustomerStatementLine[]; }

export interface SalesQuotationLine {
  id: string;
  productId: string;
  productName: string;
  qty: number;
  unitPrice: number;
  taxRatePercent: number;
}
export interface SalesQuotation {
  id: string;
  quoteNumber: string;
  customerName: string;
  customerEmail: string | null;
  customerPhone: string | null;
  quoteDate: string;
  expiryDate: string | null;
  status: string;
  notes: string | null;
  lines: SalesQuotationLine[];
  salesPerson?: string | null;
}
export interface CreateQuotationLineRequest { productId: string; productName: string; qty: number; unitPrice: number; taxRatePercent: number; }
export interface CreateQuotationRequest { customerName: string; customerEmail: string | null; customerPhone: string | null; expiryDate: string | null; notes: string | null; lines: CreateQuotationLineRequest[]; salesPerson?: string | null; }

export interface DeliveryLine {
  id: string;
  soLineId: string;
  productId: string;
  productName: string;
  orderedQty: number;
  deliveredQty: number;
}

export interface Delivery {
  id: string;
  deliveryNumber: string;
  soId: string;
  soNumber: string;
  customerName: string;
  deliveryAddress: string | null;
  scheduledDate: string;
  actualDate: string | null;
  status: string;
  trackingNumber: string | null;
  notes: string | null;
  createdAt: string;
  lines?: DeliveryLine[] | null;
}
export interface CreateDeliveryLineRequest { soLineId: string; productId: string; productName: string; orderedQty: number; deliveredQty: number; }
export interface CreateDeliveryRequest { soId: string; scheduledDate: string; deliveryAddress: string | null; trackingNumber: string | null; notes: string | null; lines?: CreateDeliveryLineRequest[] | null; }
export interface DispatchDeliveryRequest { trackingNumber: string | null; }

export interface SalesCommission {
  id: string;
  salesPerson: string;
  periodFrom: string;
  periodTo: string;
  totalSales: number;
  commissionRate: number;
  commissionAmount: number;
  status: string;
  notes: string | null;
  createdAt: string;
}
export interface CreateSalesCommissionRequest { salesPerson: string; periodFrom: string; periodTo: string; totalSales: number; commissionRate: number; notes: string | null; }

@Injectable({ providedIn: 'root' })
export class SalesService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/sales`;

  getOrders(): Promise<SalesOrder[]> { return firstValueFrom(this.http.get<SalesOrder[]>(`${this.base}/orders`)); }
  getOrder(id: string): Promise<SalesOrder> { return firstValueFrom(this.http.get<SalesOrder>(`${this.base}/orders/${id}`)); }
  createOrder(r: CreateSalesOrderRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/orders`, r)); }
  submitOrder(id: string, overrideCreditLimit = false): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/submit`, { overrideCreditLimit })); }
  confirmOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/confirm`, {})); }
  rejectOrder(id: string, reason: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/reject`, { reason })); }
  fulfillOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/fulfill`, {})); }
  partialFulfillOrder(id: string, lines: { lineId: string; fulfilledQty: number }[]): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/partial-fulfill`, { lines })); }
  cancelOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/cancel`, {})); }
  downloadSalesOrderPdf(id: string): Promise<Blob> { return firstValueFrom(this.http.get(`${this.base}/orders/${id}/pdf`, { responseType: 'blob' })); }
  downloadProformaPdf(id: string): Promise<Blob> { return firstValueFrom(this.http.get(`${this.base}/orders/${id}/proforma-pdf`, { responseType: 'blob' })); }
  getArAging(asOf?: string, fromDate?: string): Promise<ArAging> {
    const params: Record<string, string> = {};
    if (asOf) params['asOf'] = asOf;
    if (fromDate) params['fromDate'] = fromDate;
    return firstValueFrom(this.http.get<ArAging>(`${this.base}/ar-aging`, { params }));
  }

  getQuotations(): Promise<SalesQuotation[]> { return firstValueFrom(this.http.get<SalesQuotation[]>(`${this.base}/quotations`)); }
  getQuotation(id: string): Promise<SalesQuotation> { return firstValueFrom(this.http.get<SalesQuotation>(`${this.base}/quotations/${id}`)); }
  createQuotation(r: CreateQuotationRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/quotations`, r)); }
  sendQuotation(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/quotations/${id}/send`, {})); }
  acceptQuotation(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/quotations/${id}/accept`, {})); }
  rejectQuotation(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/quotations/${id}/reject`, {})); }
  convertQuotationToOrder(id: string): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/quotations/${id}/convert`, {})); }
  downloadQuotationPdf(id: string): Promise<Blob> { return firstValueFrom(this.http.get(`${this.base}/quotations/${id}/pdf`, { responseType: 'blob' })); }

  getCustomers(): Promise<Customer[]> { return firstValueFrom(this.http.get<Customer[]>(`${this.base}/customers`)); }
  createCustomer(r: CreateCustomerRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/customers`, r)); }
  updateCustomer(id: string, r: UpdateCustomerRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/customers/${id}`, r)); }
  deleteCustomer(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/customers/${id}`)); }

  getInvoices(): Promise<CustomerInvoice[]> { return firstValueFrom(this.http.get<CustomerInvoice[]>(`${this.base}/invoices`)); }
  createInvoice(r: CreateCustomerInvoiceRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/invoices`, r)); }
  recordPayment(id: string, r: RecordInvoicePaymentRequest): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/invoices/${id}/pay`, r)); }
  downloadInvoicePdf(id: string): Promise<Blob> { return firstValueFrom(this.http.get(`${this.base}/invoices/${id}/pdf`, { responseType: 'blob' })); }
  emailInvoice(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/invoices/${id}/email`, {})); }
  getCustomerStatement(customerId: string): Promise<CustomerStatement> { return firstValueFrom(this.http.get<CustomerStatement>(`${this.base}/customers/${customerId}/statement`)); }
  downloadCustomerStatementPdf(customerId: string): Promise<Blob> { return firstValueFrom(this.http.get(`${this.base}/customers/${customerId}/statement/pdf`, { responseType: 'blob' })); }

  getDeliveries(): Promise<Delivery[]> { return firstValueFrom(this.http.get<Delivery[]>(`${this.base}/deliveries`)); }
  createDelivery(r: CreateDeliveryRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/deliveries`, r)); }
  dispatchDelivery(id: string, r: DispatchDeliveryRequest): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/deliveries/${id}/dispatch`, r)); }
  deliverDelivery(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/deliveries/${id}/deliver`, {})); }
  cancelDelivery(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/deliveries/${id}/cancel`, {})); }
  downloadDeliveryNotePdf(id: string): Promise<Blob> { return firstValueFrom(this.http.get(`${this.base}/deliveries/${id}/pdf`, { responseType: 'blob' })); }

  getCommissions(): Promise<SalesCommission[]> { return firstValueFrom(this.http.get<SalesCommission[]>(`${this.base}/commissions`)); }
  createCommission(r: CreateSalesCommissionRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/commissions`, r)); }
  approveCommission(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/commissions/${id}/approve`, {})); }
  payCommission(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/commissions/${id}/pay`, {})); }

  getCreditNotes(): Promise<CreditNote[]> { return firstValueFrom(this.http.get<CreditNote[]>(`${this.base}/credit-notes`)); }
  createCreditNote(r: CreateCreditNoteRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/credit-notes`, r)); }
  approveCreditNote(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/credit-notes/${id}/approve`, {})); }

  getTickets(): Promise<SupportTicket[]> { return firstValueFrom(this.http.get<SupportTicket[]>(`${this.base}/tickets`)); }
  getTicket(id: string): Promise<SupportTicketDetail> { return firstValueFrom(this.http.get<SupportTicketDetail>(`${this.base}/tickets/${id}`)); }
  createTicket(r: CreateTicketRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/tickets`, r)); }
  assignTicket(id: string, assignedTo: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/tickets/${id}/assign`, { assignedTo })); }
  resolveTicket(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/tickets/${id}/resolve`, {})); }
  closeTicket(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/tickets/${id}/close`, {})); }
  reopenTicket(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/tickets/${id}/reopen`, {})); }
  addComment(ticketId: string, author: string, content: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/tickets/${ticketId}/comments`, { author, content })); }
  escalateTicket(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/tickets/${id}/escalate`, {})); }

  getReturns(): Promise<SalesReturn[]> { return firstValueFrom(this.http.get<SalesReturn[]>(`${this.base}/returns`)); }
  createReturn(r: CreateSalesReturnRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/returns`, r)); }
  approveReturn(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/returns/${id}/approve`, {})); }
  receiveReturn(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/returns/${id}/receive`, {})); }
  cancelReturn(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/returns/${id}/cancel`, {})); }

  getOverdueInvoices(): Promise<OverdueInvoice[]> { return firstValueFrom(this.http.get<OverdueInvoice[]>(`${this.base}/dunning/overdue`)); }
  getDunningNotices(): Promise<DunningNotice[]> { return firstValueFrom(this.http.get<DunningNotice[]>(`${this.base}/dunning/notices`)); }
  createDunningNotice(invoiceId: string): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/dunning/notices`, { invoiceId })); }

  getGstSummary(year: number, month: number): Promise<GstSummary> { return firstValueFrom(this.http.get<GstSummary>(`${this.base}/gst-summary?year=${year}&month=${month}`)); }

  getPriceLists(): Promise<PriceList[]> { return firstValueFrom(this.http.get<PriceList[]>(`${this.base}/price-lists`)); }
  getPriceList(id: string): Promise<PriceList> { return firstValueFrom(this.http.get<PriceList>(`${this.base}/price-lists/${id}`)); }
  createPriceList(r: CreatePriceListRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/price-lists`, r)); }
  updatePriceList(id: string, r: UpdatePriceListRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/price-lists/${id}`, r)); }
  deletePriceList(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/price-lists/${id}`)); }
  upsertPriceListLine(priceListId: string, r: UpsertPriceListLineRequest): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/price-lists/${priceListId}/lines`, r)); }
  removePriceListLine(priceListId: string, productId: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/price-lists/${priceListId}/lines/${productId}`)); }
  getProductPrice(priceListId: string, productId: string): Promise<{ unitPrice: number }> { return firstValueFrom(this.http.get<{ unitPrice: number }>(`${this.base}/price-lists/${priceListId}/price/${productId}`)); }
}

export interface CreditNote {
  id: string;
  creditNoteNumber: string;
  invoiceId: string;
  invoiceNumber: string;
  customerName: string;
  creditNoteDate: string;
  amount: number;
  reason: string;
  status: string;
  createdAt: string;
}
export interface CreateCreditNoteRequest { invoiceId: string; creditNoteDate: string; amount: number; reason: string; }

export interface SupportTicket {
  id: string;
  ticketNumber: string;
  customerName: string;
  subject: string;
  status: string;
  priority: string;
  assignedTo: string | null;
  createdAt: string;
  resolvedAt: string | null;
  slaResponseDue: string | null;
  slaResolutionDue: string | null;
  slaBreached: boolean;
  escalationLevel: number;
}
export interface TicketComment { id: string; author: string; content: string; createdAt: string; }
export interface SupportTicketDetail extends SupportTicket { description: string; comments: TicketComment[]; }
export interface CreateTicketRequest { customerName: string; subject: string; description: string; priority: string; }

export interface PriceListLine { id: string; productId: string; productName: string; unitPrice: number; }
export interface PriceList { id: string; name: string; description: string | null; isActive: boolean; createdAt: string; lines: PriceListLine[]; }
export interface CreatePriceListRequest { name: string; description: string | null; }
export interface UpdatePriceListRequest { name: string; description: string | null; isActive: boolean; }
export interface UpsertPriceListLineRequest { productId: string; productName: string; unitPrice: number; }

export interface GstMonthLine { period: string; taxableAmount: number; inputTax: number; cgst: number; sgst: number; }
export interface GstSummary {
  year: number; month: number;
  totalSales: number; totalPurchases: number;
  outputTax: number; inputTax: number; netTax: number;
  outputLines: GstMonthLine[]; inputLines: GstMonthLine[];
}

export interface SalesReturnLine { id: string; productId: string; productName: string; qty: number; unitPrice: number; }
export interface SalesReturn {
  id: string;
  returnNumber: string;
  salesOrderId: string | null;
  soNumber: string | null;
  customerName: string;
  returnDate: string;
  reason: string;
  status: string;
  notes: string | null;
  lines: SalesReturnLine[];
}
export interface CreateReturnLineRequest { productId: string; productName: string; qty: number; unitPrice: number; }
export interface CreateSalesReturnRequest { salesOrderId: string | null; customerName: string; reason: string; notes: string | null; lines: CreateReturnLineRequest[]; }

export interface OverdueInvoice { id: string; invoiceNumber: string; customerName: string; outstanding: number; dueDate: string; daysOverdue: number; currentDunningLevel: number; }
export interface DunningNotice { id: string; noticeNumber: string; invoiceId: string; invoiceNumber: string; customerName: string; outstandingAmount: number; dueDate: string; daysOverdue: number; level: number; sentDate: string; status: string; }

export interface ArAgingLine {
  customerName: string;
  current: number;
  days30: number;
  days60: number;
  days90: number;
  over90: number;
  total: number;
}
export interface ArAging {
  totalCurrent: number;
  totalDays30: number;
  totalDays60: number;
  totalDays90: number;
  totalOver90: number;
  grandTotal: number;
  lines: ArAgingLine[];
}
