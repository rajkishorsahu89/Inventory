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

// AQL
export interface AqlSamplingRow { id: string; lotSizeMin: number; lotSizeMax: number; sampleSize: number; acceptNumber: number; rejectNumber: number; }
export interface AqlPlan { id: string; name: string; aqlLevel: string; rows: AqlSamplingRow[]; }
export interface CreateAqlRowRequest { lotSizeMin: number; lotSizeMax: number; sampleSize: number; acceptNumber: number; rejectNumber: number; }
export interface CreateAqlPlanRequest { name: string; aqlLevel: string; rows: CreateAqlRowRequest[]; }
export interface AqlEvaluateRequest { lotSize: number; defectsFound: number; planId: string; }
export interface AqlEvaluationResult { sampleSize: number; acceptNumber: number; rejectNumber: number; decision: string; }

// Templates
export interface InspectionTemplateLineDto { id: string; checkPoint: string; criteria: string | null; sortOrder: number; }
export interface InspectionTemplate { id: string; name: string; productId: string | null; productName: string | null; supplierId: string | null; supplierName: string | null; instructions: string | null; lines: InspectionTemplateLineDto[]; createdAt: string; }
export interface CreateTemplateLineRequest { checkPoint: string; criteria: string | null; sortOrder: number; }
export interface CreateTemplateRequest { name: string; productId: string | null; productName: string | null; supplierId: string | null; supplierName: string | null; instructions: string | null; lines: CreateTemplateLineRequest[]; }

// NCR
export interface Ncr { id: string; ncrNumber: string; source: string; title: string; description: string | null; inspectionId: string | null; productName: string | null; disposition: string; status: string; assignedTo: string | null; dueDate: string | null; closingNotes: string | null; closedAt: string | null; createdAt: string; }
export interface CreateNcrRequest { source: string; title: string; description: string | null; inspectionId: string | null; productName: string | null; disposition: string; assignedTo: string | null; dueDate: string | null; }
export interface UpdateNcrRequest { source: string; title: string; description: string | null; productName: string | null; disposition: string; status: string; assignedTo: string | null; dueDate: string | null; }

// Metrics
export interface MonthlyQualityRow { month: number; monthName: string; total: number; passed: number; failed: number; }
export interface SupplierQualityRow { supplierName: string; total: number; passed: number; passRate: number; }
export interface ProductQualityRow { productName: string; totalLines: number; failedLines: number; failRate: number; }
export interface QualityMetrics {
  totalInspections: number; passed: number; failed: number; pending: number;
  passRate: number; firstPassYield: number;
  totalNcrs: number; openNcrs: number;
  totalCorrectiveActions: number; openCas: number; overdueCas: number;
  byMonth: MonthlyQualityRow[]; bySupplier: SupplierQualityRow[]; topFailingProducts: ProductQualityRow[];
}

// Documents
export interface QualityDocument { id: string; docNumber: string; title: string; docType: string; revision: string; status: string; effectiveDate: string | null; reviewDate: string | null; approvedBy: string | null; content: string | null; filePath: string | null; createdAt: string; updatedAt: string; }
export interface CreateDocumentRequest { title: string; docType: string; revision: string; effectiveDate: string | null; reviewDate: string | null; approvedBy: string | null; content: string | null; filePath: string | null; }
export interface UpdateDocumentRequest { title: string; docType: string; revision: string; status: string; effectiveDate: string | null; reviewDate: string | null; approvedBy: string | null; content: string | null; filePath: string | null; }

@Injectable({ providedIn: 'root' })
export class QualityService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/quality`;

  getInspections(): Promise<QualityInspection[]> { return firstValueFrom(this.http.get<QualityInspection[]>(`${this.base}/inspections`)); }
  getInspection(id: string): Promise<QualityInspection> { return firstValueFrom(this.http.get<QualityInspection>(`${this.base}/inspections/${id}`)); }
  createInspection(r: CreateInspectionRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/inspections`, r)); }
  closeInspection(id: string, r: CloseInspectionRequest): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/inspections/${id}/close`, r)); }
  evaluateAql(id: string, r: AqlEvaluateRequest): Promise<AqlEvaluationResult> { return firstValueFrom(this.http.post<AqlEvaluationResult>(`${this.base}/inspections/${id}/evaluate-aql`, r)); }
  applyTemplate(inspectionId: string, templateId: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/inspections/${inspectionId}/apply-template/${templateId}`, {})); }

  getCorrectiveActions(): Promise<CorrectiveAction[]> { return firstValueFrom(this.http.get<CorrectiveAction[]>(`${this.base}/corrective-actions`)); }
  createCorrectiveAction(r: CreateCorrectiveActionRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/corrective-actions`, r)); }
  updateCorrectiveAction(id: string, r: UpdateCorrectiveActionRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/corrective-actions/${id}`, r)); }
  closeCorrectiveAction(id: string, r: CloseCorrectiveActionRequest): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/corrective-actions/${id}/close`, r)); }
  deleteCorrectiveAction(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/corrective-actions/${id}`)); }

  getAqlPlans(): Promise<AqlPlan[]> { return firstValueFrom(this.http.get<AqlPlan[]>(`${this.base}/aql-plans`)); }
  createAqlPlan(r: CreateAqlPlanRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/aql-plans`, r)); }
  deleteAqlPlan(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/aql-plans/${id}`)); }

  getTemplates(): Promise<InspectionTemplate[]> { return firstValueFrom(this.http.get<InspectionTemplate[]>(`${this.base}/templates`)); }
  createTemplate(r: CreateTemplateRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/templates`, r)); }
  updateTemplate(id: string, r: CreateTemplateRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/templates/${id}`, r)); }
  deleteTemplate(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/templates/${id}`)); }

  getNcrs(): Promise<Ncr[]> { return firstValueFrom(this.http.get<Ncr[]>(`${this.base}/ncrs`)); }
  createNcr(r: CreateNcrRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/ncrs`, r)); }
  updateNcr(id: string, r: UpdateNcrRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/ncrs/${id}`, r)); }
  closeNcr(id: string, closingNotes: string | null): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/ncrs/${id}/close`, { closingNotes })); }
  deleteNcr(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/ncrs/${id}`)); }

  getMetrics(year?: number): Promise<QualityMetrics> { return firstValueFrom(this.http.get<QualityMetrics>(`${this.base}/metrics`, { params: year ? { year } : {} })); }

  getDocuments(type?: string, status?: string): Promise<QualityDocument[]> { return firstValueFrom(this.http.get<QualityDocument[]>(`${this.base}/documents`, { params: { ...(type ? { type } : {}), ...(status ? { status } : {}) } })); }
  getDocument(id: string): Promise<QualityDocument> { return firstValueFrom(this.http.get<QualityDocument>(`${this.base}/documents/${id}`)); }
  createDocument(r: CreateDocumentRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/documents`, r)); }
  updateDocument(id: string, r: UpdateDocumentRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/documents/${id}`, r)); }
  changeDocumentStatus(id: string, status: string): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/documents/${id}/status`, { status })); }
  deleteDocument(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/documents/${id}`)); }
}
