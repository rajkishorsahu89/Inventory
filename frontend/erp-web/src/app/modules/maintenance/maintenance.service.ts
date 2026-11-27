import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface MaintenanceSchedule {
  id: string; title: string; assetId: string | null; assetName: string | null;
  frequency: string; nextDueDate: string; lastCompletedAt: string | null;
  assignedTo: string | null; instructions: string | null; isActive: boolean;
  pendingPoId: string | null;
  activeWorkOrderId: string | null; activeWorkOrderNumber: string | null;
  createdAt: string;
  scheduleType: string; meterUnit: string | null;
  meterThreshold: number | null; currentMeterReading: number | null;
  lastMeterReadingAt: string | null;
}
export interface MaintenanceWorkOrder {
  id: string; workOrderNumber: string; scheduleId: string | null;
  assetId: string | null; assetName: string | null;
  title: string; description: string | null; status: string; priority: string;
  assignedTo: string | null; dueDate: string;
  estimatedCost: number; actualCost: number | null;
  completedAt: string | null; notes: string | null; createdAt: string;
  openedAt: string; slaResponseHours: number | null; slaResolutionHours: number | null;
  respondedAt: string | null; responseBreached: boolean; resolutionBreached: boolean;
}
export interface CreateScheduleRequest {
  title: string; assetId: string | null; assetName: string | null;
  frequency: string; nextDueDate: string; assignedTo: string | null; instructions: string | null;
  scheduleType: string; meterUnit: string | null; meterThreshold: number | null;
}
export interface CreateWorkOrderRequest {
  scheduleId: string | null; assetId: string | null; assetName: string | null;
  title: string; description: string | null;
  priority: string; assignedTo: string | null; dueDate: string;
  estimatedCost: number;
  slaResponseHours?: number | null; slaResolutionHours?: number | null;
}
export interface MeterReadingDto {
  id: string; scheduleId: string; readingValue: number; readingDate: string;
  readingBy: string | null; triggeredWorkOrderId: string | null;
}
export interface PartLineDto {
  id: string; workOrderId: string; productId: string | null; productName: string;
  qtyRequired: number; unit: string; qtyIssued: number; issuedAt: string | null;
}
export interface MaintenanceCostReport {
  byAsset: { assetName: string; totalCost: number; workOrderCount: number }[];
  byMonth: { month: number; monthName: string; totalCost: number; count: number }[];
  byStatus: { status: string; count: number }[];
  totalCost: number; totalWorkOrders: number; slaBreachCount: number;
}

@Injectable({ providedIn: 'root' })
export class MaintenanceService {
  private http = inject(HttpClient);
  private base = API_BASE_URL;

  getSchedules() { return firstValueFrom(this.http.get<MaintenanceSchedule[]>(`${this.base}/api/maintenance/schedules`)); }
  createSchedule(r: CreateScheduleRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/maintenance/schedules`, r)); }
  updateSchedule(id: string, r: CreateScheduleRequest) { return firstValueFrom(this.http.put(`${this.base}/api/maintenance/schedules/${id}`, r)); }
  toggleSchedule(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/maintenance/schedules/${id}/toggle`, {})); }
  deleteSchedule(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/maintenance/schedules/${id}`)); }
  generateWorkOrder(scheduleId: string) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/maintenance/schedules/${scheduleId}/generate`, {})); }
  generatePo(scheduleId: string, supplierId: string, supplierName: string, expectedDate?: string, notes?: string) {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/maintenance/schedules/${scheduleId}/generate-po`, { supplierId, supplierName, expectedDate: expectedDate || null, notes: notes || null }));
  }

  getWorkOrders(status?: string) {
    const qs = status ? `?status=${status}` : '';
    return firstValueFrom(this.http.get<MaintenanceWorkOrder[]>(`${this.base}/api/maintenance/work-orders${qs}`));
  }
  getWorkOrdersByAsset(assetId: string) {
    return firstValueFrom(this.http.get<MaintenanceWorkOrder[]>(`${this.base}/api/maintenance/work-orders/by-asset/${assetId}`));
  }
  getWorkOrder(id: string) { return firstValueFrom(this.http.get<MaintenanceWorkOrder>(`${this.base}/api/maintenance/work-orders/${id}`)); }
  createWorkOrder(r: CreateWorkOrderRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/maintenance/work-orders`, r)); }
  updateStatus(id: string, status: string, notes?: string, actualCost?: number) {
    return firstValueFrom(this.http.post(`${this.base}/api/maintenance/work-orders/${id}/status`, { status, notes, actualCost }));
  }

  // Meter readings
  logMeterReading(scheduleId: string, readingValue: number, readingBy?: string) {
    return firstValueFrom(this.http.post<{ triggeredWorkOrderId: string | null }>(`${this.base}/api/maintenance/schedules/${scheduleId}/meter-reading`, { readingValue, readingBy: readingBy || null }));
  }
  getMeterReadings(scheduleId: string) {
    return firstValueFrom(this.http.get<MeterReadingDto[]>(`${this.base}/api/maintenance/schedules/${scheduleId}/meter-readings`));
  }

  // Parts
  getPartLines(workOrderId: string) {
    return firstValueFrom(this.http.get<PartLineDto[]>(`${this.base}/api/maintenance/work-orders/${workOrderId}/parts`));
  }
  addPartLine(workOrderId: string, req: { productId?: string | null; productName: string; qtyRequired: number; unit: string }) {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/maintenance/work-orders/${workOrderId}/parts`, req));
  }
  removePartLine(workOrderId: string, lineId: string) {
    return firstValueFrom(this.http.delete(`${this.base}/api/maintenance/work-orders/${workOrderId}/parts/${lineId}`));
  }
  issueParts(workOrderId: string, lineId: string) {
    return firstValueFrom(this.http.post(`${this.base}/api/maintenance/work-orders/${workOrderId}/parts/${lineId}/issue`, {}));
  }

  // Reports
  getCostReport(year: number) {
    return firstValueFrom(this.http.get<MaintenanceCostReport>(`${this.base}/api/maintenance/reports/costs?year=${year}`));
  }
}
