import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface AiSettings {
  aiEnabled: boolean;
  enabledModules: string[];
}

export interface UpdateAiSettingsRequest {
  aiEnabled: boolean;
  enabledModules: string[] | null;
}

@Injectable({ providedIn: 'root' })
export class AiSettingsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation/ai-settings`;

  get(): Promise<AiSettings> {
    return firstValueFrom(this.http.get<AiSettings>(this.baseUrl));
  }

  update(request: UpdateAiSettingsRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(this.baseUrl, request));
  }
}
