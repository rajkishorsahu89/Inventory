import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface PosDailyBarDto { date: string; count: number; revenue: number; }
export interface PosRecentSaleDto { receiptNumber: string; customerName: string | null; totalAmount: number; paymentMethod: string; saleDate: string; }
export interface PosTodayPaymentDto { method: string; count: number; revenue: number; }
export interface PosTopProductTodayDto { productName: string; productCode: string; qty: number; revenue: number; }
export interface PosDashboardDto {
  totalSalesToday: number;
  revenuToday: number;
  totalSalesThisMonth: number;
  revenueThisMonth: number;
  totalTransactions: number;
  allTimeRevenue: number;
  avgSaleToday: number;
  itemsSoldToday: number;
  last7Days: PosDailyBarDto[];
  recentSales: PosRecentSaleDto[];
  todayByPayment: PosTodayPaymentDto[];
  hourlySalesToday: PosHourlySalesDto[];
  topProductsToday: PosTopProductTodayDto[];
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
  payments?: PosSalePaymentDto[];
}

export interface PosCustomerDto {
  name: string;
  phone: string | null;
  address: string | null;
}

export interface PosVariantDto {
  id: string;
  sku: string;
  attributeValues: Record<string, string>;
  unitPrice: number;
  currentStock: number;
}

export interface PosProductDto {
  id: string;
  name: string;
  sku: string;
  unitPrice: number;
  currentStock: number;
  reorderLevel: number;
  unit: string;
  imageUrl: string | null;
  category: string | null;
  taxRatePercent: number;
  variants?: PosVariantDto[] | null;
}

export interface PosDailySalesDto { date: string; count: number; revenue: number; }
export interface PosPaymentBreakdownDto { method: string; count: number; revenue: number; }
export interface PosTopProductDto { productName: string; productCode: string; totalQty: number; totalRevenue: number; }
export interface PosTopCustomerDto { customerName: string; totalOrders: number; totalRevenue: number; }
export interface PosHourlySalesDto { hour: number; count: number; revenue: number; }
export interface PosDayOfWeekSalesDto { day: string; count: number; revenue: number; }
export interface PosReportsDto {
  totalSales: number; totalRevenue: number; avgSaleValue: number; topPaymentMethod: string;
  avgItemsPerSale: number; peakHour: number; totalVoided: number; revenueGrowthPct: number;
  dailySales: PosDailySalesDto[];
  paymentBreakdown: PosPaymentBreakdownDto[];
  topProducts: PosTopProductDto[];
  topCustomers: PosTopCustomerDto[];
  salesByHour: PosHourlySalesDto[];
  salesByDayOfWeek: PosDayOfWeekSalesDto[];
}

export interface CreatePosSaleLineRequest {
  productCode: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  discountPct: number;
  productId?: string | null;
}

export interface PosSalePaymentDto { method: string; amount: number; }
export interface PosSalePaymentRequest { method: string; amount: number; }
export interface PosDiscountRuleDto { id: string; category: string; discountPct: number; minCartValue: number | null; validFrom: string | null; validTo: string | null; isActive: boolean; }
export interface SaveDiscountRuleRequest { category: string; discountPct: number; minCartValue: number | null; validFrom: string | null; validTo: string | null; isActive: boolean; }
export interface PosHardwareSettingsDto { cashDrawerWebhookUrl: string | null; receiptPrinterWebhookUrl: string | null; printReceiptOnSale: boolean; }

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
  loyaltyPointsUsed?: number;
  payments?: PosSalePaymentRequest[];
}

export interface ReturnLineRequest { saleLineId: string; returnQty: number; }
export interface CreateReturnRequest { lines: ReturnLineRequest[]; reason: string; }

export interface CustomerLoyaltyDto {
  name: string;
  totalOrders: number;
  totalSpend: number;
  lastPurchase: string | null;
  tier: 'Bronze' | 'Silver' | 'Gold';
  earnedPoints: number;
  usedPoints: number;
  availablePoints: number;
}

export interface ShiftClosePaymentRow { method: string; count: number; revenue: number; }
export interface ShiftCloseDto {
  shiftDate: string;
  totalSales: number;
  totalRevenue: number;
  voidCount: number;
  returnCount: number;
  returnAmount: number;
  netRevenue: number;
  byPaymentMethod: ShiftClosePaymentRow[];
}

export interface SaveShiftCloseDenomination { value: number; count: number; }
export interface SaveShiftCloseRequest {
  shiftDate: string;
  countedCash: number;
  recordedCash: number;
  variance: number;
  notes?: string;
  denominations: SaveShiftCloseDenomination[];
}
export interface ShiftCloseHistoryItem {
  id: string;
  shiftDate: string;
  countedCash: number;
  recordedCash: number;
  variance: number;
  notes?: string;
  closedBy: string;
  closedAt: string;
  denominations: SaveShiftCloseDenomination[];
}

export interface ProfitLossLineDto { label: string; amount: number; }
export interface ProfitLossDto {
  from: string;
  to: string;
  grossRevenue: number;
  returns: number;
  netRevenue: number;
  taxCollected: number;
  discountsGiven: number;
  revenueByDay: ProfitLossLineDto[];
}

export interface GstPeriodRowDto {
  period: string;
  invoiceCount: number;
  taxableAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  totalGst: number;
}

export interface GstSummaryDto {
  year: number;
  rows: GstPeriodRowDto[];
  totalTaxable: number;
  totalCgst: number;
  totalSgst: number;
  totalGst: number;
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
  createSale(r: CreatePosSaleRequest): Promise<{ id: string; receiptNumber: string }> {
    return firstValueFrom(this.http.post<{ id: string; receiptNumber: string }>(`${this.base}/sales`, r));
  }
  voidSale(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/sales/${id}/void`, {})); }
  returnSale(id: string, r: CreateReturnRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/sales/${id}/return`, r));
  }
  getReports(params: { days?: number; from?: string; to?: string } = {}): Promise<PosReportsDto> {
    const p: Record<string, string> = {};
    if (params.days) p['days'] = String(params.days);
    if (params.from) p['from'] = params.from;
    if (params.to) p['to'] = params.to;
    return firstValueFrom(this.http.get<PosReportsDto>(`${this.base}/reports`, { params: p }));
  }
  getGstSummary(opts: { year?: number; from?: string; to?: string } = {}): Promise<GstSummaryDto> {
    const p: Record<string, string> = {};
    if (opts.year) p['year'] = String(opts.year);
    if (opts.from) p['from'] = opts.from;
    if (opts.to) p['to'] = opts.to;
    return firstValueFrom(this.http.get<GstSummaryDto>(`${this.base}/reports/gst`, { params: p }));
  }
  getCustomerLoyalty(name: string): Promise<CustomerLoyaltyDto | null> {
    return firstValueFrom(this.http.get<CustomerLoyaltyDto>(`${this.base}/customers/loyalty`, { params: { name } }))
      .catch(() => null);
  }
  getShiftClose(date?: string): Promise<ShiftCloseDto> {
    const params: Record<string, string> = {};
    if (date) params['date'] = date;
    return firstValueFrom(this.http.get<ShiftCloseDto>(`${this.base}/shift-close`, { params }));
  }
  saveShiftClose(request: SaveShiftCloseRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.base}/shift-close`, request));
  }
  getShiftCloseHistory(from?: string, to?: string, limit = 100): Promise<ShiftCloseHistoryItem[]> {
    const params: Record<string, string> = { limit: String(limit) };
    if (from) params['from'] = from;
    if (to)   params['to']   = to;
    return firstValueFrom(this.http.get<ShiftCloseHistoryItem[]>(`${this.base}/shift-close/history`, { params }));
  }
  getProfitLoss(from?: string, to?: string): Promise<ProfitLossDto> {
    const params: Record<string, string> = {};
    if (from) params['from'] = from;
    if (to) params['to'] = to;
    return firstValueFrom(this.http.get<ProfitLossDto>(`${this.base}/reports/profit-loss`, { params }));
  }

  getDiscountRules(): Promise<PosDiscountRuleDto[]> {
    return firstValueFrom(this.http.get<PosDiscountRuleDto[]>(`${this.base}/discount-rules`));
  }
  createDiscountRule(r: SaveDiscountRuleRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/discount-rules`, r));
  }
  updateDiscountRule(id: string, r: SaveDiscountRuleRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/discount-rules/${id}`, r));
  }
  deleteDiscountRule(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/discount-rules/${id}`));
  }
  getApplicableDiscounts(categories: string[], cartValue: number): Promise<PosDiscountRuleDto[]> {
    const params: Record<string, string | string[]> = { cartValue: String(cartValue) };
    if (categories.length) params['categories'] = categories;
    return firstValueFrom(this.http.get<PosDiscountRuleDto[]>(`${this.base}/discount-rules/applicable`, { params }));
  }
  getHardwareSettings(): Promise<PosHardwareSettingsDto> {
    return firstValueFrom(this.http.get<PosHardwareSettingsDto>(`${this.base}/settings/hardware`));
  }
  saveHardwareSettings(s: PosHardwareSettingsDto): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/settings/hardware`, s));
  }
}
