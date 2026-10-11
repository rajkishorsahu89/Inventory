import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

interface AiSettings {
  aiEnabled: boolean;
  enabledModules: string[]; // empty = all modules enabled
}

@Injectable({ providedIn: 'root' })
export class AiFeatureService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation/ai-settings`;

  private readonly _isEnabled = signal(false);
  private readonly _enabledModules = signal<string[]>([]);

  readonly isEnabled = this._isEnabled.asReadonly();
  readonly enabledModules = this._enabledModules.asReadonly();

  isModuleEnabled(moduleId: string): boolean {
    if (!this._isEnabled()) return false;
    const modules = this._enabledModules();
    // Empty list = all modules enabled (no module-level restrictions)
    return modules.length === 0 || modules.includes(moduleId.toLowerCase());
  }

  async load(): Promise<void> {
    try {
      const settings = await firstValueFrom(this.http.get<AiSettings>(this.baseUrl));
      this._isEnabled.set(settings.aiEnabled);
      this._enabledModules.set(settings.enabledModules ?? []);
    } catch {
      this._isEnabled.set(false);
      this._enabledModules.set([]);
    }
  }
}
