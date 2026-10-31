import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type CallAgentStatus = 'Active' | 'Paused' | 'Draft';
export type CallDirection = 'Outbound' | 'Inbound';
export type CallGoal = 'BookAppointment' | 'QualifyLead' | 'FollowUp' | 'Survey';
export type CallLogStatus = 'Completed' | 'NoAnswer' | 'Busy' | 'Failed' | 'Voicemail' | 'InProgress';
export type CallOutcome = 'AppointmentBooked' | 'Qualified' | 'NotInterested' | 'CallbackRequested' | 'Voicemail' | 'NoOutcome';
export type AgentVoice = 'male-en-us' | 'female-en-us' | 'male-en-gb' | 'female-en-gb' | 'male-en-au' | 'female-en-au';

export interface CallAgent {
  id: string;
  name: string;
  description?: string | null;
  status: CallAgentStatus;
  direction: CallDirection;
  goal: CallGoal;
  agentVoice: AgentVoice;
  agentPersonaName: string;
  greeting: string;
  maxAttempts: number;
  retryIntervalHours: number;
  callWindowStart: string;
  callWindowEnd: string;
  totalCalls?: number;
  connectedCalls?: number;
  appointmentsBooked?: number;
  createdAt: string;
  updatedAt: string;
}

export interface CallLog {
  id: string;
  agentId: string;
  contactName: string;
  contactPhone: string;
  direction: CallDirection;
  status: CallLogStatus;
  outcome: CallOutcome;
  durationSeconds: number;
  startedAt: string;
  transcriptSummary?: string | null;
  recordingUrl?: string | null;
}

export interface CreateCallAgentRequest {
  name: string;
  description: string | null;
  direction: CallDirection;
  goal: CallGoal;
  agentVoice: AgentVoice;
  agentPersonaName: string;
  greeting: string;
  maxAttempts: number;
  retryIntervalHours: number;
  callWindowStart: string;
  callWindowEnd: string;
}

@Injectable({ providedIn: 'root' })
export class CallAgentService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/crm/ai-call-agents`;

  getAll(): Promise<CallAgent[]> {
    return firstValueFrom(this.http.get<CallAgent[]>(this.base));
  }

  getById(id: string): Promise<CallAgent> {
    return firstValueFrom(this.http.get<CallAgent>(`${this.base}/${id}`));
  }

  create(req: CreateCallAgentRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(this.base, req));
  }

  update(id: string, req: Partial<CreateCallAgentRequest>): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/${id}`, req));
  }

  setStatus(id: string, status: CallAgentStatus): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${this.base}/${id}/status`, { status }));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/${id}`));
  }

  getLogs(agentId: string): Promise<CallLog[]> {
    return firstValueFrom(this.http.get<CallLog[]>(`${this.base}/${agentId}/logs`));
  }
}
