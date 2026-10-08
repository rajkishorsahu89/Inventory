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

  disconnect(): void {
    this.hub?.stop();
    this.hub = null;
  }
}
