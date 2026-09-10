import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

@Injectable({ providedIn: 'root' })
export class EntitlementService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation`;

  getActiveModules(): Promise<string[]> {
    return firstValueFrom(this.http.get<string[]>(`${this.baseUrl}/modules`));
  }
}
