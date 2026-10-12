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
}

export interface CreateSoLineRequest { productId: string; productName: string; qty: number; unitPrice: number; }
export interface CreateSalesOrderRequest { customerName: string; customerEmail: string | null; customerPhone: string | null; notes: string | null; lines: CreateSoLineRequest[]; }

export interface Customer {
  id: string;
  name: string;
  email: string | null;
  phone: string | null;
  contactPerson: string | null;
  address: string | null;
  isActive: boolean;
  createdAt: string;
}
export interface CreateCustomerRequest { name: string; email: string | null; phone: string | null; contactPerson: string | null; address: string | null; }
export interface UpdateCustomerRequest { name: string; email: string | null; phone: string | null; contactPerson: string | null; address: string | null; }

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
}
export interface CreateCustomerInvoiceRequest { soId: string; invoiceNumber: string; invoiceDate: string; dueDate: string | null; totalAmount: number; notes: string | null; }
export interface RecordInvoicePaymentRequest { amount: number; }

@Injectable({ providedIn: 'root' })
export class SalesService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/sales`;

  getOrders(): Promise<SalesOrder[]> { return firstValueFrom(this.http.get<SalesOrder[]>(`${this.base}/orders`)); }
  getOrder(id: string): Promise<SalesOrder> { return firstValueFrom(this.http.get<SalesOrder>(`${this.base}/orders/${id}`)); }
  createOrder(r: CreateSalesOrderRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/orders`, r)); }
  confirmOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/confirm`, {})); }
  fulfillOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/fulfill`, {})); }
  cancelOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/orders/${id}/cancel`, {})); }

  getCustomers(): Promise<Customer[]> { return firstValueFrom(this.http.get<Customer[]>(`${this.base}/customers`)); }
  createCustomer(r: CreateCustomerRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/customers`, r)); }
  updateCustomer(id: string, r: UpdateCustomerRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/customers/${id}`, r)); }
  deleteCustomer(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/customers/${id}`)); }

  getInvoices(): Promise<CustomerInvoice[]> { return firstValueFrom(this.http.get<CustomerInvoice[]>(`${this.base}/invoices`)); }
  createInvoice(r: CreateCustomerInvoiceRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/invoices`, r)); }
  recordPayment(id: string, r: RecordInvoicePaymentRequest): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/invoices/${id}/pay`, r)); }
}
