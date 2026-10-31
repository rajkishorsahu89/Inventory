import { Component, input, signal } from '@angular/core';
import { IconComponent } from './icon.component';

@Component({
  selector: 'app-ai-insight-bar',
  standalone: true,
  imports: [IconComponent],
  template: `
    @if (!dismissed()) {
      <div
        [class]="
          'mb-5 flex items-start gap-4 rounded-[5px] p-4 text-white shadow-[var(--shadow-sm)] ' +
          (tone() === 'sky'
            ? 'bg-gradient-to-r from-sky-500 to-blue-600'
            : 'bg-gradient-to-r from-primary to-violet-600')
        "
      >
        <span class="mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-xl bg-white/15">
          <app-icon name="sparkle" [size]="4" />
        </span>
        <div class="min-w-0 flex-1">
          <p class="text-[13px] font-bold">{{ title() }}</p>
          <p class="mt-0.5 text-[11px] leading-relaxed text-white/80">{{ body() }}</p>
          @if (chips().length > 0) {
            <div class="mt-2.5 flex flex-wrap gap-1.5">
              @for (chip of chips(); track chip) {
                <span class="rounded-full border border-white/25 bg-white/15 px-2.5 py-0.5 text-[11px] font-semibold">
                  {{ chip }}
                </span>
              }
            </div>
          }
        </div>
        <button
          type="button"
          (click)="dismissed.set(true)"
          class="flex size-7 shrink-0 items-center justify-center rounded-lg text-white/60 transition-colors hover:bg-white/15 hover:text-white"
          aria-label="Dismiss"
        >
          <app-icon name="x" [size]="3.5" />
        </button>
      </div>
    }
  `,
})
export class AiInsightBarComponent {
  title = input.required<string>();
  body = input.required<string>();
  chips = input<string[]>([]);
  tone = input<'violet' | 'sky'>('violet');

  dismissed = signal(false);
}
