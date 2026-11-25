import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type AutomationChannel = 'WhatsApp' | 'Instagram' | 'FacebookMessenger' | 'AICallAgent';
export type FlowStatus = 'Active' | 'Paused' | 'Draft';

export type TriggerType =
  | 'NewConversation'
  | 'KeywordReceived'
  | 'ButtonReplied'
  | 'ListReplied'
  | 'StageChanged'
  | 'NoReply'
  | 'BusinessHoursStart'
  | 'BusinessHoursEnd'
  | 'LeadAssigned'
  | 'Manual'
  | 'CommentOnPost'
  | 'StoryMention';

export type ActionType =
  | 'SendTemplate'
  | 'SendMessage'
  | 'SendInteractiveList'
  | 'Wait'
  | 'AssignAgent'
  | 'MoveStage'
  | 'AddLabel'
  | 'CreateTask'
  | 'ReplyToComment';

export interface InteractiveListRow {
  id: string;
  title: string;
  description?: string;
}

export interface InteractiveListSection {
  title: string;
  rows: InteractiveListRow[];
}

export interface AutomationTrigger {
  type: TriggerType;
  keyword?: string;
  buttonPayload?: string;
  stageId?: string;
  noReplyHours?: number;
  postId?: string;
}

export interface AutomationStep {
  id: string;
  order: number;
  actionType: ActionType;
  templateId?: string;
  templateName?: string;
  messageBody?: string;
  waitMinutes?: number;
  agentId?: string;
  agentName?: string;
  stageId?: string;
  stageName?: string;
  labelId?: string;
  labelName?: string;
  taskTitle?: string;
  replyText?: string;
  listButtonText?: string;
  listSectionsJson?: string;
}

export interface AutomationFlow {
  id: string;
  channel: AutomationChannel;
  name: string;
  description?: string | null;
  status: FlowStatus;
  trigger: AutomationTrigger;
  steps: AutomationStep[];
  stopOnReply: boolean;
  createdAt: string;
  updatedAt: string;
  totalRuns?: number;
  lastTriggeredAt?: string | null;
}

export interface AutomationRunLog {
  id: string;
  flowId: string;
  conversationId: string;
  contactName: string;
  status: 'Running' | 'Completed' | 'Stopped' | 'Failed';
  startedAt: string;
  completedAt?: string | null;
  stepLogs: { stepOrder: number; actionType: string; executedAt: string; result: string }[];
}

export interface CreateFlowRequest {
  channel: AutomationChannel;
  name: string;
  description?: string | null;
  trigger: AutomationTrigger;
  steps: Omit<AutomationStep, 'id'>[];
  stopOnReply: boolean;
}

@Injectable({ providedIn: 'root' })
export class AutomationService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/crm/automation`;

  getAll(channel?: AutomationChannel): Promise<AutomationFlow[]> {
    const qs = channel ? `?channel=${channel}` : '';
    return firstValueFrom(this.http.get<AutomationFlow[]>(`${this.base}/flows${qs}`));
  }

  getById(id: string): Promise<AutomationFlow> {
    return firstValueFrom(this.http.get<AutomationFlow>(`${this.base}/flows/${id}`));
  }

  create(req: CreateFlowRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/flows`, req));
  }

  update(id: string, req: Partial<CreateFlowRequest>): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/flows/${id}`, req));
  }

  setStatus(id: string, status: FlowStatus): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${this.base}/flows/${id}/status`, { status }));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/flows/${id}`));
  }

  getLogs(flowId: string): Promise<AutomationRunLog[]> {
    return firstValueFrom(this.http.get<AutomationRunLog[]>(`${this.base}/flows/${flowId}/logs`));
  }
}
