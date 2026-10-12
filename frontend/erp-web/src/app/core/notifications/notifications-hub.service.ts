import { Injectable, OnDestroy, inject } from '@angular/core';
import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { AppNotification } from './notification.service';
import { API_BASE_URL } from '../api/api.config';
import { AuthService } from '../auth/auth.service';

export type NewNotificationCallback = (n: AppNotification) => void;

@Injectable({ providedIn: 'root' })
export class NotificationsHubService implements OnDestroy {
  private connection: HubConnection | null = null;
  private callbacks: NewNotificationCallback[] = [];
  private readonly auth = inject(AuthService);

  async start(): Promise<void> {
    if (this.connection) return;

    const token = this.auth.token();
    if (!token) return;

    this.connection = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/notifications`, {
        accessTokenFactory: () => this.auth.token() ?? '',
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    this.connection.on('NewNotification', (notification: AppNotification) => {
      this.callbacks.forEach(cb => cb(notification));
    });

    try {
      await this.connection.start();
    } catch {
      this.connection = null;
    }
  }

  onNewNotification(callback: NewNotificationCallback): () => void {
    this.callbacks.push(callback);
    return () => {
      this.callbacks = this.callbacks.filter(c => c !== callback);
    };
  }

  async stop(): Promise<void> {
    await this.connection?.stop();
    this.connection = null;
  }

  ngOnDestroy(): void {
    this.stop();
  }
}
