import { Injectable } from '@angular/core';
import { CreatePosSaleRequest } from './pos.service';

const QUEUE_KEY = 'pos_offline_queue';

@Injectable({ providedIn: 'root' })
export class PosOfflineQueueService {
  private queue: { sale: CreatePosSaleRequest; queuedAt: string }[] = [];

  constructor() { this.load(); }

  get pendingCount() { return this.queue.length; }

  get isOnline() { return navigator.onLine; }

  enqueue(sale: CreatePosSaleRequest): void {
    this.queue.push({ sale, queuedAt: new Date().toISOString() });
    this.save();
  }

  getPending() { return [...this.queue]; }

  dequeue(index: number): void {
    this.queue.splice(index, 1);
    this.save();
  }

  private load(): void {
    try {
      const raw = localStorage.getItem(QUEUE_KEY);
      this.queue = raw ? JSON.parse(raw) : [];
    } catch { this.queue = []; }
  }

  private save(): void {
    try { localStorage.setItem(QUEUE_KEY, JSON.stringify(this.queue)); } catch { }
  }
}
