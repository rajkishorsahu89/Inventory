import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';
import { CustomerAuthService } from './customer-auth.service';

export interface CustomerMe {
  id: string;
  name: string;
  email: string | null;
  phone: string | null;
  contactPerson: string | null;
  address: string | null;
  isActive: boolean;
}

export interface CustomerOrderLine {
  id: string;
  productName: string;
  qty: number;
  unitPrice: number;
  lineTotal: number;
}

export interface CustomerOrder {
  id: string;
  soNumber: string;
  status: string;
  orderDate: string;
  notes: string | null;
  totalAmount: number;
  lines: CustomerOrderLine[];
}

export interface CustomerInvoice {
  id: string;
  invoiceNumber: string;
  soNumber: string;
  invoiceDate: string;
  dueDate: string | null;
  totalAmount: number;
  amountPaid: number;
  outstanding: number;
  status: string;
}

@Injectable({ providedIn: 'root' })
export class CustomerPortalService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(CustomerAuthService);

  private get headers(): HttpHeaders {
    return new HttpHeaders({ Authorization: `Bearer ${this.auth.token()}` });
  }

  getMe(): Promise<CustomerMe> {
    return firstValueFrom(this.http.get<CustomerMe>(`${API_BASE_URL}/api/customer-portal/me`, { headers: this.headers }));
  }

  getOrders(): Promise<CustomerOrder[]> {
    return firstValueFrom(this.http.get<CustomerOrder[]>(`${API_BASE_URL}/api/customer-portal/orders`, { headers: this.headers }));
  }

  getInvoices(): Promise<CustomerInvoice[]> {
    return firstValueFrom(this.http.get<CustomerInvoice[]>(`${API_BASE_URL}/api/customer-portal/invoices`, { headers: this.headers }));
  }

  submitTicket(req: { subject: string; description: string; priority: string }): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${API_BASE_URL}/api/customer-portal/tickets`, req, { headers: this.headers }));
  }
}
