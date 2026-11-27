import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface WorkflowStep { id: string; stepOrder: number; stepName: string; approverType: string; approverId: string; daysToRespond: number; isParallel: boolean; escalateTo: string | null; stepCondition: string | null; stepConditionValue: number | null; }
export interface WorkflowDefinition { id: string; name: string; entityType: string; triggerCondition: string; triggerValue: number | null; isActive: boolean; stepCount: number; createdAt: string; steps?: WorkflowStep[]; }
export interface WorkflowDecision { id: string; stepOrder: number; decision: string; actorId: string; notes: string | null; decidedAt: string; }
export interface WorkflowInstance { id: string; definitionId: string; definitionName: string; entityType: string; entityId: string; status: string; currentStepOrder: number; createdAt: string; decisions: WorkflowDecision[]; submittedByUserId?: string | null; stepDeadline?: string | null; entityRef?: string | null; }
export interface CreateDefinitionRequest { name: string; entityType: string; triggerCondition: string; triggerValue: number | null; steps: { stepOrder: number; stepName: string; approverType: string; approverId: string; daysToRespond: number; isParallel: boolean; escalateTo: string | null; stepCondition: string | null; stepConditionValue: number | null; }[]; }
export interface EntityTypeBreakdown { entityType: string; total: number; pending: number; approved: number; rejected: number; }
export interface DefinitionStats { id: string; name: string; entityType: string; isActive: boolean; totalRuns: number; pending: number; approved: number; rejected: number; approvalRate: number; }
export interface WorkflowDashboard { totalDefinitions: number; activeDefinitions: number; totalInstances: number; pendingInstances: number; approvedInstances: number; rejectedInstances: number; byEntityType: EntityTypeBreakdown[]; definitionStats: DefinitionStats[]; recentActivity: WorkflowInstance[]; }
export interface WorkflowDelegation { id: string; delegatorEmail: string; delegateEmail: string; fromDate: string; toDate: string; isActive: boolean; reason: string | null; createdAt: string; }
export interface CreateDelegationRequest { delegatorEmail: string; delegateEmail: string; fromDate: string; toDate: string; reason: string | null; }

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
  getPending() { return firstValueFrom(this.http.get<WorkflowInstance[]>(`${this.base}/api/workflows/pending`)); }
  getInstance(id: string) { return firstValueFrom(this.http.get<WorkflowInstance>(`${this.base}/api/workflows/instances/${id}`)); }
  decide(instanceId: string, decision: string, notes: string | null) {
    return firstValueFrom(this.http.post(`${this.base}/api/workflows/instances/${instanceId}/decide`, { decision, notes }));
  }
  getPendingEntityIds(entityType: string) {
    return firstValueFrom(this.http.get<string[]>(`${this.base}/api/workflows/pending-entity-ids?entityType=${entityType}`));
  }
  getInstanceByEntity(entityType: string, entityId: string) {
    return firstValueFrom(this.http.get<WorkflowInstance | null>(`${this.base}/api/workflows/instances/by-entity?entityType=${entityType}&entityId=${entityId}`));
  }
  getInstancesForDefinition(definitionId: string) {
    return firstValueFrom(this.http.get<WorkflowInstance[]>(`${this.base}/api/workflows/definitions/${definitionId}/instances`));
  }
  getDashboard() {
    return firstValueFrom(this.http.get<WorkflowDashboard>(`${this.base}/api/workflows/dashboard`));
  }

  // Delegation
  getDelegations() { return firstValueFrom(this.http.get<WorkflowDelegation[]>(`${this.base}/api/workflows/delegations`)); }
  createDelegation(r: CreateDelegationRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/workflows/delegations`, r)); }
  deleteDelegation(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/workflows/delegations/${id}`)); }

  // Escalation
  getOverdueInstances() { return firstValueFrom(this.http.get<WorkflowInstance[]>(`${this.base}/api/workflows/instances/overdue`)); }
}
