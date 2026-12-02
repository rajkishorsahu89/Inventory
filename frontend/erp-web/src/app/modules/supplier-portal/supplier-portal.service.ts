import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';
import { SupplierAuthService } from './supplier-auth.service';

export interface SupplierMe {
  id: string;
  name: string;
  email: string;
  phone: string | null;
  contactPerson: string | null;
  address: string | null;
  orgLogoUrl: string | null;
}

export interface SupplierPoLine {
  id: string;
  productName: string;
  orderedQty: number;
  receivedQty: number;
  unitPrice: number;
}

export interface SupplierPo {
  id: string;
  poNumber: string;
  status: string;
  orderDate: string;
  expectedDate: string | null;
  notes: string | null;
  totalAmount: number;
  acknowledgedAt: string | null;
  acknowledgementNote: string | null;
  lines: SupplierPoLine[];
}

export interface SupplierInvoice {
  id: string;
  invoiceNumber: string;
  poNumber: string;
  invoiceDate: string;
  dueDate: string | null;
  totalAmount: number;
  amountPaid: number;
  outstanding: number;
  status: string;
}

export interface SupplierDocument {
  id: string;
  documentType: string;
  fileName: string;
  description: string | null;
  poId: string | null;
  uploadedAt: string;
}

export interface SupplierRfqLine {
  id: string;
  productName: string;
  qty: number;
  unitPrice: number | null;
}

export interface SupplierRfq {
  id: string;
  rfqNumber: string;
  status: string;
  rfqDate: string;
  expiryDate: string | null;
  notes: string | null;
  lines: SupplierRfqLine[];
}

@Injectable({ providedIn: 'root' })
export class SupplierPortalService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(SupplierAuthService);

  private get headers(): HttpHeaders {
    return new HttpHeaders({ Authorization: `Bearer ${this.auth.token()}` });
  }

  getMe(): Promise<SupplierMe> {
    return firstValueFrom(this.http.get<SupplierMe>(`${API_BASE_URL}/api/supplier-portal/me`, { headers: this.headers }));
  }

  getPurchaseOrders(): Promise<SupplierPo[]> {
    return firstValueFrom(this.http.get<SupplierPo[]>(`${API_BASE_URL}/api/supplier-portal/purchase-orders`, { headers: this.headers }));
  }

  getInvoices(): Promise<SupplierInvoice[]> {
    return firstValueFrom(this.http.get<SupplierInvoice[]>(`${API_BASE_URL}/api/supplier-portal/invoices`, { headers: this.headers }));
  }

  submitInvoice(req: { poId: string; invoiceNumber: string; invoiceDate: string; dueDate: string | null; totalAmount: number; notes: string | null; attachment?: File | null }): Promise<{ id: string }> {
    const fd = new FormData();
    fd.append('poId', req.poId);
    fd.append('invoiceNumber', req.invoiceNumber);
    fd.append('invoiceDate', req.invoiceDate);
    if (req.dueDate) fd.append('dueDate', req.dueDate);
    fd.append('totalAmount', String(req.totalAmount));
    if (req.notes) fd.append('notes', req.notes);
    if (req.attachment) fd.append('attachment', req.attachment);
    return firstValueFrom(this.http.post<{ id: string }>(`${API_BASE_URL}/api/supplier-portal/invoices`, fd, { headers: this.headers }));
  }

  acknowledgePo(poId: string, note: string | null): Promise<{ id: string; acknowledgedAt: string }> {
    return firstValueFrom(this.http.post<{ id: string; acknowledgedAt: string }>(
      `${API_BASE_URL}/api/supplier-portal/purchase-orders/${poId}/acknowledge`,
      { note }, { headers: this.headers }));
  }

  submitDeliveryNotification(poId: string, req: {
    deliveredDate: string | null;
    notes: string | null;
    lines: { poLineId: string; deliveredQty: number }[];
  }): Promise<{ id: string; grnNumber: string }> {
    return firstValueFrom(this.http.post<{ id: string; grnNumber: string }>(
      `${API_BASE_URL}/api/supplier-portal/purchase-orders/${poId}/delivery-notification`,
      req, { headers: this.headers }));
  }

  getDocuments(): Promise<SupplierDocument[]> {
    return firstValueFrom(this.http.get<SupplierDocument[]>(`${API_BASE_URL}/api/supplier-portal/documents`, { headers: this.headers }));
  }

  uploadDocument(formData: FormData): Promise<SupplierDocument> {
    return firstValueFrom(this.http.post<SupplierDocument>(`${API_BASE_URL}/api/supplier-portal/documents`, formData, { headers: this.headers }));
  }

  getRfqs(): Promise<SupplierRfq[]> {
    return firstValueFrom(this.http.get<SupplierRfq[]>(`${API_BASE_URL}/api/supplier-portal/rfqs`, { headers: this.headers }));
  }

  respondToRfq(rfqId: string, req: { notes: string | null; lines: { lineId: string; quotedPrice: number }[] }): Promise<{ id: string; status: string }> {
    return firstValueFrom(this.http.post<{ id: string; status: string }>(
      `${API_BASE_URL}/api/supplier-portal/rfqs/${rfqId}/respond`,
      req, { headers: this.headers }));
  }
}
