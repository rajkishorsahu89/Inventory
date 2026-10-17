import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AiReportRegistry } from '../../core/ai-report/ai-report.registry';
import { AiReportService } from '../../core/ai-report/ai-report.service';
import { AiReport, AiReportHistoryItem, AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { AiReportViewerComponent } from './ai-report-viewer.component';
import { ButtonComponent } from './button.component';
import { IconComponent } from './icon.component';
import { ModalComponent } from './modal.component';

@Component({
  selector: 'app-ai-report-panel',
  standalone: true,
  imports: [DatePipe, FormsModule, AiReportViewerComponent, ButtonComponent, IconComponent, ModalComponent],
  template: `
    <app-modal
      title="AI Report Generator"
      [subtitle]="activeProvider() ? activeProvider()!.moduleLabel + ' · AI-powered insights from your live data' : 'Generate AI-powered insights for any module'"
      icon="sparkle"
      maxWidth="720px"
      (close)="closed.emit()"
    >
      <div class="p-6 space-y-5">

        @if (activeProvider(); as provider) {
          <!-- Module badge + history toggle -->
          <div class="flex items-center justify-between">
            <span class="inline-flex items-center gap-1.5 rounded-full bg-primary/10 px-3 py-1 text-[11px] font-semibold text-primary">
              <app-icon name="sparkle" [size]="3" />
              {{ provider.moduleLabel }} Module
            </span>
            @if (!report()) {
              <button
                type="button"
                (click)="toggleHistory()"
                class="inline-flex items-center gap-1 text-[11px] font-medium text-fg-muted hover:text-primary"
              >
                <app-icon name="clock" [size]="3" />
                {{ showHistory() ? 'New report' : 'History' }}
              </button>
            }
          </div>

          <!-- History view -->
          @if (showHistory()) {
            <div class="space-y-2">
              @if (historyLoading()) {
                <p class="text-[13px] text-fg-muted">Loading history…</p>
              } @else if (history().length === 0) {
                <p class="text-[13px] text-fg-muted">No reports generated yet for this module.</p>
              } @else {
                @for (item of history(); track item.id) {
                  <button
                    type="button"
                    (click)="loadFromHistory(item)"
                    class="w-full rounded-xl border border-border bg-surface p-3.5 text-left hover:border-primary/40 hover:bg-primary/5 transition-colors"
                  >
                    <p class="text-[11px] font-semibold text-fg">{{ item.templateLabel ?? 'Custom report' }}</p>
                    <p class="mt-0.5 text-[11px] text-fg-muted line-clamp-1">{{ item.prompt }}</p>
                    <p class="mt-1 text-[11px] text-fg-subtle">{{ item.generatedAt | date:'d MMM y, h:mm a' }}</p>
                  </button>
                }
              }
            </div>
          }

          <!-- Generate form -->
          @if (!showHistory() && !report()) {
            <div>
              <p class="mb-2 text-[11px] font-semibold text-fg-muted">Quick templates</p>
              <div class="flex flex-wrap gap-2">
                @for (t of provider.templates; track t.id) {
                  <button
                    type="button"
                    (click)="applyTemplate(t)"
                    [class]="activeTemplateId() === t.id
                      ? 'rounded-full border border-primary/50 bg-primary/10 px-3 py-1 text-[11px] font-medium text-primary'
                      : 'rounded-full border border-border bg-surface px-3 py-1 text-[11px] font-medium text-fg-muted hover:border-primary/40 hover:text-primary'"
                  >
                    {{ t.label }}
                  </button>
                }
              </div>
            </div>

            <div>
              <label class="mb-1.5 block text-[11px] font-semibold text-fg-muted">Custom prompt (optional)</label>
              <textarea
                [(ngModel)]="customPrompt"
                name="aiPrompt"
                rows="3"
                placeholder="e.g. Focus on conversion rate trends and top performers…"
                class="w-full resize-none rounded-xl border border-border bg-surface px-3.5 py-2.5 text-[13px] text-fg placeholder:text-fg-subtle outline-none focus:border-primary focus:ring-2 focus:ring-primary/20"
              ></textarea>
            </div>

            @if (error()) {
              <p class="text-[13px] text-danger">{{ error() }}</p>
            }

            <div class="flex justify-end border-t border-border pt-4">
              <app-button [loading]="loading()" [disabled]="!activeTemplateId() && !customPrompt.trim()" (click)="generate()">
                <app-icon name="sparkle" [size]="3.5" />
                Generate Report
              </app-button>
            </div>
          }

          <!-- Report viewer -->
          @if (report(); as r) {
            <app-ai-report-viewer [report]="r" />
            <div class="flex justify-between border-t border-border pt-4">
              <app-button variant="secondary" (click)="reset()">
                <app-icon name="chevron-left" [size]="3.5" />
                New report
              </app-button>
              <app-button variant="secondary" (click)="closed.emit()">Close</app-button>
            </div>
          }
        } @else {
          <p class="text-[13px] text-fg-muted">No AI report providers registered.</p>
        }
      </div>
    </app-modal>
  `,
})
export class AiReportPanelComponent implements OnInit {
  closed = output<void>();
  initialModuleId = input<string | null>(null);

  private readonly registry = inject(AiReportRegistry);
  private readonly aiReportService = inject(AiReportService);

  readonly providers = signal<AiReportProvider[]>(this.registry.getAll());
  readonly activeProvider = signal<AiReportProvider | null>(null);

  ngOnInit(): void {
    const id = this.initialModuleId()?.toLowerCase() ?? null;
    const match = id ? this.providers().find((p) => p.moduleId.toLowerCase() === id) : null;
    this.activeProvider.set(match ?? this.providers()[0] ?? null);
    this.loadHistory();
  }

  readonly activeTemplateId = signal<string | null>(null);
  customPrompt = '';

  loading = signal(false);
  error = signal('');
  report = signal<AiReport | null>(null);

  showHistory = signal(false);
  history = signal<AiReportHistoryItem[]>([]);
  historyLoading = signal(false);

  toggleHistory(): void {
    this.showHistory.update((v) => !v);
  }

  async loadHistory(): Promise<void> {
    const provider = this.activeProvider();
    if (!provider) return;
    this.historyLoading.set(true);
    try {
      const items = await this.aiReportService.getHistory(provider.moduleId, 5);
      this.history.set(items);
    } catch {
      // history is non-critical — fail silently
    } finally {
      this.historyLoading.set(false);
    }
  }

  loadFromHistory(item: AiReportHistoryItem): void {
    try {
      const parsed = JSON.parse(item.reportJson) as AiReport;
      this.report.set(parsed);
      this.showHistory.set(false);
    } catch {
      // malformed history entry — ignore
    }
  }

  applyTemplate(template: ReportTemplate): void {
    this.activeTemplateId.set(template.id);
    this.customPrompt = template.defaultPrompt;
  }

  async generate(): Promise<void> {
    const provider = this.activeProvider();
    if (!provider) return;

    const prompt = this.customPrompt.trim() || this.activeTemplate()?.defaultPrompt || '';
    if (!prompt) return;

    this.loading.set(true);
    this.error.set('');
    try {
      const context = await Promise.resolve(provider.buildContext());
      const result = await this.aiReportService.generateReport({
        moduleId: provider.moduleId,
        prompt,
        context,
        templateLabel: this.activeTemplate()?.label,
      });
      this.report.set(result);
      // Refresh history so the new report appears next time
      void this.loadHistory();
    } catch (err) {
      if (err instanceof HttpErrorResponse) {
        const msg = err.error?.error ?? err.message;
        this.error.set(msg || 'Could not generate the report — check your connection and try again.');
      } else {
        this.error.set('Could not generate the report — check your connection and try again.');
      }
    } finally {
      this.loading.set(false);
    }
  }

  reset(): void {
    this.report.set(null);
    this.error.set('');
    this.activeTemplateId.set(null);
    this.customPrompt = '';
  }

  private activeTemplate(): ReportTemplate | undefined {
    const id = this.activeTemplateId();
    return this.activeProvider()?.templates.find((t) => t.id === id);
  }
}
