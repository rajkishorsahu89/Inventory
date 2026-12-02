import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface ScheduledReport {
  id: string; name: string; reportType: string; frequency: string;
  dayOfWeek: number | null; dayOfMonth: number | null; sendHourUtc: number;
  recipients: string; deliveryChannel: string; parameters: string | null;
  isActive: boolean; lastRunAt: string | null; createdAt: string;
}
export interface ScheduledReportRun {
  id: string; ranAt: string; status: string; errorMessage: string | null; recipientCount: number;
}
export interface ReportPreview { html: string; reportType: string; parameters: string | null; }

export interface CreateScheduledReportRequest {
  name: string; reportType: string; frequency: string;
  dayOfWeek: number | null; dayOfMonth: number | null;
  sendHourUtc: number; recipients: string;
  deliveryChannel: string; parameters: string | null;
}

// Per-type parameter definitions shown in the form
export interface ReportParamDef { key: string; label: string; placeholder?: string; }

export const REPORT_TYPES: { value: string; label: string; params: ReportParamDef[] }[] = [
  { value: 'SalesReport',        label: 'Sales Report',                params: [{ key: 'region', label: 'Region', placeholder: 'e.g. North, South' }, { key: 'dateRange', label: 'Date Range', placeholder: 'e.g. last30days, thisMonth' }] },
  { value: 'PurchaseReport',     label: 'Purchase Report',             params: [{ key: 'vendor', label: 'Vendor', placeholder: 'e.g. Supplier A' }] },
  { value: 'InventoryReport',    label: 'Inventory Report',            params: [{ key: 'warehouse', label: 'Warehouse', placeholder: 'e.g. Main Warehouse' }, { key: 'category', label: 'Category', placeholder: 'e.g. Electronics' }] },
  { value: 'StockReport',        label: 'Stock Movement Report',       params: [{ key: 'dateRange', label: 'Date Range', placeholder: 'e.g. last7days' }] },
  { value: 'FinanceReport',      label: 'Finance / P&L Report',        params: [{ key: 'fiscalPeriod', label: 'Fiscal Period', placeholder: 'e.g. Q3-2026' }, { key: 'costCenter', label: 'Cost Center', placeholder: 'Optional' }] },
  { value: 'HRReport',           label: 'HR Summary Report',           params: [{ key: 'department', label: 'Department', placeholder: 'e.g. Engineering' }, { key: 'employeeStatus', label: 'Employee Status', placeholder: 'Active / All' }] },
  { value: 'PayrollReport',      label: 'Payroll Report',              params: [{ key: 'payPeriod', label: 'Pay Period', placeholder: 'e.g. Nov-2026' }, { key: 'department', label: 'Department', placeholder: 'Optional' }] },
  { value: 'SubscriptionReport', label: 'Subscription Revenue Report', params: [{ key: 'plan', label: 'Plan', placeholder: 'All Plans' }] },
  { value: 'ProjectReport',      label: 'Project Status Report',       params: [{ key: 'status', label: 'Status Filter', placeholder: 'e.g. At Risk, All' }] },
  { value: 'CustomReport',       label: 'Custom Report',               params: [] },
];

@Injectable({ providedIn: 'root' })
export class ScheduledReportsService {
  private http = inject(HttpClient);
  private base = API_BASE_URL;

  getAll() { return firstValueFrom(this.http.get<ScheduledReport[]>(`${this.base}/api/scheduled-reports`)); }
  create(r: CreateScheduledReportRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/scheduled-reports`, r)); }
  update(id: string, r: CreateScheduledReportRequest) { return firstValueFrom(this.http.put(`${this.base}/api/scheduled-reports/${id}`, r)); }
  toggle(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/scheduled-reports/${id}/toggle`, {})); }
  delete(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/scheduled-reports/${id}`)); }
  getRunHistory(id: string) { return firstValueFrom(this.http.get<ScheduledReportRun[]>(`${this.base}/api/scheduled-reports/${id}/runs`)); }
  preview(reportType: string, parameters: string | null) {
    return firstValueFrom(this.http.post<ReportPreview>(`${this.base}/api/scheduled-reports/preview`, { reportType, parameters }));
  }
}
