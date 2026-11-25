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

export interface WorkOrderOperation {
  id: string;
  workCenterId: string;
  workCenterName: string;
  operationName: string;
  plannedDurationHrs: number;
  actualDurationHrs: number | null;
  sequence: number;
  status: string;
}

export interface WorkOrderScrap {
  id: string;
  productId: string;
  productName: string;
  qty: number;
  reason: string;
  isRework: boolean;
  recordedAt: string;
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
  isSubcontracted: boolean;
  subcontractorName: string | null;
  subcontractPORef: string | null;
  progressPct: number;
  createdAt: string;
  lines: WorkOrderLine[];
  operations: WorkOrderOperation[];
  scraps: WorkOrderScrap[];
}

export interface WorkCenter {
  id: string;
  name: string;
  description: string | null;
  capacity: number;
  isActive: boolean;
  createdAt: string;
}

export interface MrpSuggestion {
  bomId: string;
  bomNumber: string;
  productId: string;
  productName: string;
  suggestedQty: number;
  currentStock: number;
  reason: string;
}

export interface WorkCenterUtilisation {
  workCenterId: string;
  workCenterName: string;
  capacity: number;
  plannedHrs: number;
  actualHrs: number;
  utilisationPct: number;
}

export interface CreateWorkOrderRequest { bomId: string; plannedQty: number; plannedStartDate: string; plannedEndDate: string; notes: string | null; priority?: string; isSubcontracted?: boolean; subcontractorName?: string | null; subcontractPORef?: string | null; }
export interface UpdateWorkOrderCostsRequest { labourCost: number; materialCost: number; }
export interface UpdateBomRequest { productId: string; productName: string; outputQty: number; unit: string; lines: CreateBomLineRequest[]; }
export interface AddWorkOrderOperationRequest { workCenterId: string; operationName: string; plannedDurationHrs: number; sequence: number; }
export interface RecordScrapRequest { productId: string; productName: string; qty: number; reason: string; isRework: boolean; }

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
  updateWorkOrderProgress(id: string, progressPct: number): Promise<void> { return firstValueFrom(this.http.patch<void>(`${this.base}/work-orders/${id}/progress`, { progressPct })); }
  issueWorkOrderMaterials(woId: string, lineId: string, componentProductId: string, qty: number): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/work-orders/${woId}/issue`, { lineId, componentProductId, qty }));
  }

  addOperation(woId: string, r: AddWorkOrderOperationRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/work-orders/${woId}/operations`, r));
  }
  completeOperation(woId: string, opId: string, actualDurationHrs: number): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/work-orders/${woId}/operations/${opId}/complete`, { actualDurationHrs }));
  }
  deleteOperation(woId: string, opId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/work-orders/${woId}/operations/${opId}`));
  }

  recordScrap(woId: string, r: RecordScrapRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/work-orders/${woId}/scraps`, r));
  }

  getWorkCenters(): Promise<WorkCenter[]> { return firstValueFrom(this.http.get<WorkCenter[]>(`${this.base}/work-centers`)); }
  createWorkCenter(r: { name: string; description: string | null; capacity: number }): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/work-centers`, r));
  }
  updateWorkCenter(id: string, r: { name: string; description: string | null; capacity: number }): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/work-centers/${id}`, r));
  }
  toggleWorkCenter(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/work-centers/${id}/toggle`, {})); }
  deleteWorkCenter(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/work-centers/${id}`)); }

  getMrpSuggestions(): Promise<MrpSuggestion[]> { return firstValueFrom(this.http.get<MrpSuggestion[]>(`${this.base}/mrp/suggestions`)); }

  getCapacityReport(): Promise<WorkCenterUtilisation[]> { return firstValueFrom(this.http.get<WorkCenterUtilisation[]>(`${this.base}/capacity`)); }
}
