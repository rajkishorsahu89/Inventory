import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface BomLine {
  id: string;
  componentProductId: string;
  componentName: string;
  qty: number;
  unit: string;
  notes: string | null;
}

export interface Bom {
  id: string;
  bomNumber: string;
  productId: string;
  productName: string;
  outputQty: number;
  unit: string;
  isActive: boolean;
  createdAt: string;
  lines: BomLine[];
}

export interface CreateBomLineRequest { componentProductId: string; componentName: string; qty: number; unit: string; notes: string | null; }
export interface CreateBomRequest { productId: string; productName: string; outputQty: number; unit: string; lines: CreateBomLineRequest[]; }

export interface WorkOrderLine {
  id: string;
  componentProductId: string;
  componentName: string;
  requiredQty: number;
  issuedQty: number;
  unit: string;
}

export interface WorkOrder {
  id: string;
  woNumber: string;
  bomId: string;
  bomNumber: string;
  productName: string;
  plannedQty: number;
  actualQty: number | null;
  status: string;
  priority: string;
  plannedStartDate: string;
  plannedEndDate: string;
  actualCompletionDate: string | null;
  notes: string | null;
  labourCost: number;
  materialCost: number;
  createdAt: string;
  lines: WorkOrderLine[];
}

export interface CreateWorkOrderRequest { bomId: string; plannedQty: number; plannedStartDate: string; plannedEndDate: string; notes: string | null; priority?: string; }
export interface UpdateWorkOrderCostsRequest { labourCost: number; materialCost: number; }
export interface UpdateBomRequest { productId: string; productName: string; outputQty: number; unit: string; lines: CreateBomLineRequest[]; }

@Injectable({ providedIn: 'root' })
export class ProductionService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/production`;

  getBoms(): Promise<Bom[]> { return firstValueFrom(this.http.get<Bom[]>(`${this.base}/boms`)); }
  getBom(id: string): Promise<Bom> { return firstValueFrom(this.http.get<Bom>(`${this.base}/boms/${id}`)); }
  createBom(r: CreateBomRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/boms`, r)); }
  updateBom(id: string, r: UpdateBomRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/boms/${id}`, r)); }
  toggleBom(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/boms/${id}/toggle`, {})); }

  getWorkOrders(): Promise<WorkOrder[]> { return firstValueFrom(this.http.get<WorkOrder[]>(`${this.base}/work-orders`)); }
  getWorkOrder(id: string): Promise<WorkOrder> { return firstValueFrom(this.http.get<WorkOrder>(`${this.base}/work-orders/${id}`)); }
  createWorkOrder(r: CreateWorkOrderRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/work-orders`, r)); }
  startWorkOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/work-orders/${id}/start`, {})); }
  holdWorkOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/work-orders/${id}/hold`, {})); }
  resumeWorkOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/work-orders/${id}/resume`, {})); }
  completeWorkOrder(id: string, actualQty: number): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/work-orders/${id}/complete`, { actualQty })); }
  cancelWorkOrder(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/work-orders/${id}/cancel`, {})); }
  updateWorkOrderCosts(id: string, r: UpdateWorkOrderCostsRequest): Promise<void> { return firstValueFrom(this.http.patch<void>(`${this.base}/work-orders/${id}/costs`, r)); }
  issueWorkOrderMaterials(woId: string, lineId: string, componentProductId: string, qty: number): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/work-orders/${woId}/issue`, { lineId, componentProductId, qty }));
  }
}
