import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class InboxStateService {
  readonly inboxUnreadCount = signal(0);
}
