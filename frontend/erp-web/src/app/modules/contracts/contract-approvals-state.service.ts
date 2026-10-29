import { Injectable, inject, signal } from '@angular/core';
import { ContractsService } from './contracts.service';

@Injectable({ providedIn: 'root' })
export class ContractApprovalsStateService {
  private readonly svc = inject(ContractsService);
  readonly pendingCount = signal(0);

  async load(): Promise<void> {
    try {
      const pending = await this.svc.getPendingApprovals();
      this.pendingCount.set(pending.length);
    } catch { /* silent — badge stays 0 */ }
  }
}
