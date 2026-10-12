import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface QualityLine {
  id: string;
  productId: string;
  productName: string;
  qty: number;
  result: string;
  notes: string | null;
}

export interface QualityInspection {
  id: string;
  referenceType: string;
  referenceId: string | null;
  inspectorName: string;
  status: string;
  createdAt: string;
  inspectedAt: string | null;
  notes: string | null;
  lines: QualityLine[];
}

export interface CreateQualityLineRequest { productId: string; productName: string; qty: number; }
export interface CreateInspectionRequest { referenceType: string; referenceId: string | null; inspectorName: string; notes: string | null; lines: CreateQualityLineRequest[]; }
export interface LineResultRequest { lineId: string; result: string; notes: string | null; }
export interface CloseInspectionRequest { overallResult: string; lineResults: LineResultRequest[]; }

export interface CorrectiveAction {
  id: string;
  inspectionId: string;
  title: string;
  description: string | null;
  assignedTo: string | null;
  dueDate: string | null;
  status: string;
  createdAt: string;
  closedAt: string | null;
  closingNotes: string | null;
}
export interface CreateCorrectiveActionRequest { inspectionId: string; title: string; description: string | null; assignedTo: string | null; dueDate: string | null; }
export interface UpdateCorrectiveActionRequest { title: string; description: string | null; assignedTo: string | null; dueDate: string | null; status: string; }
export interface CloseCorrectiveActionRequest { closingNotes: string | null; }

@Injectable({ providedIn: 'root' })
export class QualityService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/quality`;

  getInspections(): Promise<QualityInspection[]> { return firstValueFrom(this.http.get<QualityInspection[]>(`${this.base}/inspections`)); }
  getInspection(id: string): Promise<QualityInspection> { return firstValueFrom(this.http.get<QualityInspection>(`${this.base}/inspections/${id}`)); }
  createInspection(r: CreateInspectionRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/inspections`, r)); }
  closeInspection(id: string, r: CloseInspectionRequest): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/inspections/${id}/close`, r)); }

  getCorrectiveActions(): Promise<CorrectiveAction[]> { return firstValueFrom(this.http.get<CorrectiveAction[]>(`${this.base}/corrective-actions`)); }
  createCorrectiveAction(r: CreateCorrectiveActionRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/corrective-actions`, r)); }
  updateCorrectiveAction(id: string, r: UpdateCorrectiveActionRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/corrective-actions/${id}`, r)); }
  closeCorrectiveAction(id: string, r: CloseCorrectiveActionRequest): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/corrective-actions/${id}/close`, r)); }
  deleteCorrectiveAction(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/corrective-actions/${id}`)); }
}
