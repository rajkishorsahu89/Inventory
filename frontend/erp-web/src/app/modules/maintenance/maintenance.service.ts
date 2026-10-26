import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface MaintenanceSchedule {
  id: string; title: string; assetId: string | null; assetName: string | null;
  frequency: string; nextDueDate: string; lastCompletedAt: string | null;
  assignedTo: string | null; instructions: string | null; isActive: boolean; createdAt: string;
}
export interface MaintenanceWorkOrder {
  id: string; workOrderNumber: string; scheduleId: string | null;
  title: string; description: string | null; status: string; priority: string;
  assignedTo: string | null; dueDate: string; completedAt: string | null;
  notes: string | null; createdAt: string;
}
export interface CreateScheduleRequest {
  title: string; assetId: string | null; assetName: string | null;
  frequency: string; nextDueDate: string; assignedTo: string | null; instructions: string | null;
}
export interface CreateWorkOrderRequest {
  scheduleId: string | null; title: string; description: string | null;
  priority: string; assignedTo: string | null; dueDate: string;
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
  getWorkOrders(status?: string) {
    const qs = status ? `?status=${status}` : '';
    return firstValueFrom(this.http.get<MaintenanceWorkOrder[]>(`${this.base}/api/maintenance/work-orders${qs}`));
  }
  getWorkOrder(id: string) { return firstValueFrom(this.http.get<MaintenanceWorkOrder>(`${this.base}/api/maintenance/work-orders/${id}`)); }
  createWorkOrder(r: CreateWorkOrderRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/maintenance/work-orders`, r)); }
  updateStatus(id: string, status: string, notes?: string) { return firstValueFrom(this.http.post(`${this.base}/api/maintenance/work-orders/${id}/status`, { status, notes })); }
}
