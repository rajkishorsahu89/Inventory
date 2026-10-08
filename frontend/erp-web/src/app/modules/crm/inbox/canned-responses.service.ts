import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface CannedResponseDto {
  id: string;
  title: string;
  body: string;
  channel?: string;
}

@Injectable({ providedIn: 'root' })
export class CannedResponsesService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/crm/canned-responses`;

  getAll(channel?: string): Promise<CannedResponseDto[]> {
    const params: Record<string, string> = {};
    if (channel) params['channel'] = channel;
    return firstValueFrom(this.http.get<CannedResponseDto[]>(this.base, { params }));
  }

  save(id: string | null, title: string, body: string, channel?: string): Promise<CannedResponseDto> {
    if (id) {
      return firstValueFrom(this.http.put<CannedResponseDto>(`${this.base}/${id}`, { title, body, channel }));
    }
    return firstValueFrom(this.http.post<CannedResponseDto>(this.base, { title, body, channel }));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/${id}`));
  }
}
