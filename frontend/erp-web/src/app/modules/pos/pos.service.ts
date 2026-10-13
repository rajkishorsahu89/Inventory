import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface PosDashboardDto {
  totalSalesToday: number;
  revenuToday: number;
  totalSalesThisMonth: number;
  revenueThisMonth: number;
  totalTransactions: number;
  allTimeRevenue: number;
}

export interface PosSaleSummaryDto {
  id: string;
  receiptNumber: string;
  saleDate: string;
  customerName: string | null;
  customerPhone: string | null;
  totalAmount: number;
  paymentMethod: string;
  status: string;
  createdAt: string;
}

export interface PosSaleLineDto {
  id: string;
  productCode: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  discountPct: number;
  lineTotal: number;
}

export interface PosSaleDetailDto {
  id: string;
  receiptNumber: string;
  saleDate: string;
  customerName: string | null;
  customerPhone: string | null;
  customerAddress: string | null;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
  paymentMethod: string;
  status: string;
  notes: string | null;
  createdAt: string;
  lines: PosSaleLineDto[];
}

export interface PosCustomerDto {
  name: string;
  phone: string | null;
  address: string | null;
}

export interface PosProductDto {
  id: string;
  name: string;
  sku: string;
  unitPrice: number;
  currentStock: number;
  unit: string;
}

export interface CreatePosSaleLineRequest {
  productCode: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  discountPct: number;
}

export interface CreatePosSaleRequest {
  saleDate: string;
  customerName: string | null;
  customerPhone: string | null;
  customerAddress: string | null;
  discountAmount: number;
  taxAmount: number;
  paymentMethod: string;
  notes: string | null;
  lines: CreatePosSaleLineRequest[];
}

@Injectable({ providedIn: 'root' })
export class PosService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/pos`;

  getProducts(): Promise<PosProductDto[]> { return firstValueFrom(this.http.get<PosProductDto[]>(`${this.base}/products`)); }
  getCustomers(): Promise<PosCustomerDto[]> { return firstValueFrom(this.http.get<PosCustomerDto[]>(`${this.base}/customers`)); }
  getDashboard(): Promise<PosDashboardDto> { return firstValueFrom(this.http.get<PosDashboardDto>(`${this.base}/dashboard`)); }
  getSales(year?: number, month?: number): Promise<PosSaleSummaryDto[]> {
    const params: Record<string, string> = {};
    if (year) params['year'] = String(year);
    if (month) params['month'] = String(month);
    return firstValueFrom(this.http.get<PosSaleSummaryDto[]>(`${this.base}/sales`, { params }));
  }
  getSale(id: string): Promise<PosSaleDetailDto> { return firstValueFrom(this.http.get<PosSaleDetailDto>(`${this.base}/sales/${id}`)); }
  createSale(r: CreatePosSaleRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/sales`, r)); }
  voidSale(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/sales/${id}/void`, {})); }
}
