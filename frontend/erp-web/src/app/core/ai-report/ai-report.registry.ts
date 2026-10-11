import { Inject, Injectable, InjectionToken, Optional } from '@angular/core';
import { AiReportProvider } from './ai-report.types';

export const AI_REPORT_PROVIDERS = new InjectionToken<AiReportProvider[]>('AI_REPORT_PROVIDERS');

@Injectable({ providedIn: 'root' })
export class AiReportRegistry {
  private readonly providers: AiReportProvider[];

  constructor(@Optional() @Inject(AI_REPORT_PROVIDERS) providers: AiReportProvider[] | null) {
    this.providers = providers ?? [];
  }

  getAll(): AiReportProvider[] {
    return this.providers;
  }

  get(moduleId: string): AiReportProvider | undefined {
    const id = moduleId.toLowerCase();
    return this.providers.find((p) => p.moduleId.toLowerCase() === id);
  }
}
