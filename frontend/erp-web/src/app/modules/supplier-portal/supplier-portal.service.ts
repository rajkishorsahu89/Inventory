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

  submitInvoice(req: { poId: string; invoiceNumber: string; invoiceDate: string; dueDate: string | null; totalAmount: number; notes: string | null }): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${API_BASE_URL}/api/supplier-portal/invoices`, req, { headers: this.headers }));
  }
}
