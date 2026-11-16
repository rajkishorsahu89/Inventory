import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

@Injectable({ providedIn: 'root' })
export class CrmFollowUpStore {
  private readonly http = inject(HttpClient);
  readonly overdueCount = signal(0);

  load(): void {
    firstValueFrom(this.http.get<number>(`${API_BASE_URL}/api/crm/leads/overdue-follow-ups`))
      .then(count => this.overdueCount.set(count))
      .catch(() => {});
  }
}
