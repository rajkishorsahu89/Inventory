import { Injectable, inject } from '@angular/core';
import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { API_BASE_URL } from '../../../core/api/api.config';
import { ConversationDetailDto } from './conversation.service';

@Injectable({ providedIn: 'root' })
export class InboxRealtimeService {
  private hub: HubConnection | null = null;

  connect(token: string): void {
    if (this.hub) return;

    this.hub = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/crm-inbox`, { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    this.hub.start().catch(err => console.warn('CRM inbox hub:', err));
  }

  onNewMessage(handler: (detail: ConversationDetailDto) => void): void {
    this.hub?.on('NewMessage', handler);
  }

  offNewMessage(handler: (detail: ConversationDetailDto) => void): void {
    this.hub?.off('NewMessage', handler);
  }

  onConversationUpdated(handler: (summary: ConversationDetailDto) => void): void {
    this.hub?.on('ConversationUpdated', handler);
  }

  offConversationUpdated(handler: (summary: ConversationDetailDto) => void): void {
    this.hub?.off('ConversationUpdated', handler);
  }

  onConversationAssigned(handler: (summary: ConversationDetailDto) => void): void {
    this.hub?.on('ConversationAssigned', handler);
  }

  offConversationAssigned(handler: (summary: ConversationDetailDto) => void): void {
    this.hub?.off('ConversationAssigned', handler);
  }

  sendTyping(conversationId: string): void {
    this.hub?.invoke('StartTyping', conversationId).catch(() => {});
  }

  sendStopTyping(conversationId: string): void {
    this.hub?.invoke('StopTyping', conversationId).catch(() => {});
  }

  onAgentTyping(handler: (data: { conversationId: string; agentName: string }) => void): void {
    this.hub?.on('AgentTyping', handler);
  }

  offAgentTyping(handler: (data: { conversationId: string; agentName: string }) => void): void {
    this.hub?.off('AgentTyping', handler);
  }

  onAgentStoppedTyping(handler: (data: { conversationId: string }) => void): void {
    this.hub?.on('AgentStoppedTyping', handler);
  }

  offAgentStoppedTyping(handler: (data: { conversationId: string }) => void): void {
    this.hub?.off('AgentStoppedTyping', handler);
  }

  disconnect(): void {
    this.hub?.stop();
    this.hub = null;
  }
}
