import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface WorkflowStep { id: string; stepOrder: number; stepName: string; approverType: string; approverId: string; daysToRespond: number; }
export interface WorkflowDefinition { id: string; name: string; entityType: string; triggerCondition: string; triggerValue: number | null; isActive: boolean; stepCount: number; createdAt: string; steps?: WorkflowStep[]; }
export interface WorkflowDecision { id: string; stepOrder: number; decision: string; actorId: string; notes: string | null; decidedAt: string; }
export interface WorkflowInstance { id: string; definitionId: string; definitionName: string; entityType: string; entityId: string; status: string; currentStepOrder: number; createdAt: string; decisions: WorkflowDecision[]; }
export interface CreateDefinitionRequest { name: string; entityType: string; triggerCondition: string; triggerValue: number | null; steps: { stepOrder: number; stepName: string; approverType: string; approverId: string; daysToRespond: number; }[]; }

@Injectable({ providedIn: 'root' })
export class WorkflowsService {
  private http = inject(HttpClient);
  private base = API_BASE_URL;

  getDefinitions() { return firstValueFrom(this.http.get<WorkflowDefinition[]>(`${this.base}/api/workflows/definitions`)); }
  getDefinition(id: string) { return firstValueFrom(this.http.get<WorkflowDefinition>(`${this.base}/api/workflows/definitions/${id}`)); }
  create(r: CreateDefinitionRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/workflows/definitions`, r)); }
  update(id: string, r: CreateDefinitionRequest) { return firstValueFrom(this.http.put(`${this.base}/api/workflows/definitions/${id}`, r)); }
  toggle(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/workflows/definitions/${id}/toggle`, {})); }
  delete(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/workflows/definitions/${id}`)); }
  getPending(approverId: string) { return firstValueFrom(this.http.get<WorkflowInstance[]>(`${this.base}/api/workflows/pending?approverId=${approverId}`)); }
  getInstance(id: string) { return firstValueFrom(this.http.get<WorkflowInstance>(`${this.base}/api/workflows/instances/${id}`)); }
  decide(instanceId: string, actorId: string, decision: string, notes: string | null) {
    return firstValueFrom(this.http.post(`${this.base}/api/workflows/instances/${instanceId}/decide`, { actorId, decision, notes }));
  }
}
