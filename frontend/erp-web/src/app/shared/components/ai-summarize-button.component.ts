import { Component, inject, input, signal } from '@angular/core';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportService } from '../../core/ai-report/ai-report.service';
import { AiSummary } from '../../core/ai-report/ai-report.types';
import { IconComponent } from './icon.component';

@Component({
  selector: 'app-ai-summarize-button',
  standalone: true,
  imports: [IconComponent],
  template: `
    @if (aiFeature.isModuleEnabled(moduleId())) {
      <div>
        <button
          type="button"
          (click)="summarize()"
          [disabled]="loading()"
          class="inline-flex items-center gap-1.5 rounded-lg border border-primary/30 bg-primary/5 px-2.5 py-1 text-[11px] font-medium text-primary transition-colors hover:bg-primary/10 disabled:opacity-50"
        >
          <app-icon name="sparkle" [size]="3" />
          {{ loading() ? 'Summarising…' : 'AI Summary' }}
        </button>

        @if (summary(); as s) {
          <div class="mt-2 rounded-xl border border-primary/20 bg-primary/5 p-3.5">
            <p class="text-[11px] font-semibold text-primary">{{ s.headline }}</p>
            <p class="mt-1 text-[11px] leading-relaxed text-fg-muted">{{ s.body }}</p>
            <button type="button" (click)="summary.set(null)" class="mt-2 text-[11px] text-fg-subtle underline-offset-2 hover:underline">
              Dismiss
            </button>
          </div>
        }

        @if (error()) {
          <p class="mt-1 text-[11px] text-danger">{{ error() }}</p>
        }
      </div>
    }
  `,
})
export class AiSummarizeButtonComponent {
  moduleId = input.required<string>();
  sectionId = input.required<string>();
  prompt = input.required<string>();
  contextData = input<Record<string, unknown>>({});

  protected readonly aiFeature = inject(AiFeatureService);
  private readonly aiReportService = inject(AiReportService);

  loading = signal(false);
  summary = signal<AiSummary | null>(null);
  error = signal('');

  async summarize(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    this.summary.set(null);
    try {
      const result = await this.aiReportService.summarizeSection({
        moduleId: this.moduleId(),
        sectionId: this.sectionId(),
        prompt: this.prompt(),
        context: this.contextData(),
      });
      this.summary.set(result);
    } catch {
      this.error.set('Could not generate summary — try again.');
    } finally {
      this.loading.set(false);
    }
  }
}
