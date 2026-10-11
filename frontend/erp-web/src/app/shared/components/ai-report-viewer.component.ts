import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { AiReport } from '../../core/ai-report/ai-report.types';
import { BadgeComponent } from './badge.component';
import { IconComponent } from './icon.component';

@Component({
  selector: 'app-ai-report-viewer',
  standalone: true,
  imports: [DatePipe, BadgeComponent, IconComponent],
  template: `
    @if (report(); as r) {
      <div class="space-y-6">
        <!-- Header -->
        <div class="rounded-2xl bg-gradient-to-r from-primary to-violet-600 p-5 text-white">
          <div class="flex items-start gap-3">
            <span class="mt-0.5 flex size-9 shrink-0 items-center justify-center rounded-xl bg-white/15">
              <app-icon name="sparkle" [size]="5" />
            </span>
            <div class="min-w-0 flex-1">
              <h2 class="text-base font-bold">{{ r.title }}</h2>
              <p class="mt-1 text-sm leading-relaxed text-white/80">{{ r.summary }}</p>
              <p class="mt-2 text-[11px] text-white/50">Generated {{ r.generatedAt | date: 'medium' }}</p>
            </div>
          </div>
        </div>

        <!-- Key metrics -->
        @if (r.keyMetrics.length > 0) {
          <div>
            <h3 class="mb-3 text-xs font-semibold uppercase tracking-wide text-fg-muted">Key Metrics</h3>
            <div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
              @for (m of r.keyMetrics; track m.label) {
                <div class="rounded-xl border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
                  <p class="text-xs text-fg-muted">{{ m.label }}</p>
                  <p class="mt-1 text-xl font-bold text-fg">{{ m.value }}</p>
                </div>
              }
            </div>
          </div>
        }

        <!-- Sections -->
        @for (section of r.sections; track section.heading) {
          <div class="rounded-xl border border-border bg-surface p-5 shadow-[var(--shadow-xs)]">
            <h3 class="mb-2 text-sm font-semibold text-fg">{{ section.heading }}</h3>
            <p class="text-sm leading-relaxed text-fg-muted">{{ section.body }}</p>
            @if (section.bullets && section.bullets.length > 0) {
              <ul class="mt-3 space-y-1.5">
                @for (bullet of section.bullets; track bullet) {
                  <li class="flex items-start gap-2 text-sm text-fg-muted">
                    <span class="mt-1.5 size-1.5 shrink-0 rounded-full bg-primary"></span>
                    {{ bullet }}
                  </li>
                }
              </ul>
            }
          </div>
        }

        <!-- Recommendations -->
        @if (r.recommendations.length > 0) {
          <div class="rounded-xl border border-primary/20 bg-primary/5 p-5">
            <div class="mb-3 flex items-center gap-2">
              <app-icon name="sparkle" [size]="4" class="text-primary" />
              <h3 class="text-sm font-semibold text-primary">Recommendations</h3>
            </div>
            <ol class="space-y-2">
              @for (rec of r.recommendations; track $index) {
                <li class="flex items-start gap-2.5 text-sm text-fg-muted">
                  <span class="mt-0.5 flex size-5 shrink-0 items-center justify-center rounded-full bg-primary text-[11px] font-bold text-primary-fg">
                    {{ $index + 1 }}
                  </span>
                  {{ rec }}
                </li>
              }
            </ol>
          </div>
        }
      </div>
    }
  `,
})
export class AiReportViewerComponent {
  report = input.required<AiReport | null>();
}
