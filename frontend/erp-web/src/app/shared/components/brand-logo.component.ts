import { Component, input } from '@angular/core';

// AdvancedERP's mark: same bracket geometry and gradient stops as the parent
// StackKit Labs wordmark (https://stackkitlabs.com), so the product reads as
// a sibling of that brand at a glance. The inner glyph is swapped from their
// "lines of code" bars to three stacked module bars — this is an ERP, not a
// dev toolkit — while keeping the family's blue-to-magenta bracket gradient.
let instanceCounter = 0;

@Component({
  selector: 'app-brand-logo',
  standalone: true,
  template: `
    <div class="inline-flex items-center gap-2.5">
      <div [class]="chip() ? chipClasses() : ''">
        <svg [style.width.rem]="size() * 0.25" [style.height.rem]="size() * 0.25" viewBox="0 0 100 100" fill="none" aria-hidden="true">
          <defs>
            <linearGradient [attr.id]="leftGradientId" x1="24" y1="10" x2="24" y2="90" gradientUnits="userSpaceOnUse">
              <stop stop-color="#38BDF8" />
              <stop offset="0.5" stop-color="#0EA5E9" />
              <stop offset="1" stop-color="#1D4ED8" />
            </linearGradient>
            <linearGradient [attr.id]="rightGradientId" x1="76" y1="10" x2="76" y2="90" gradientUnits="userSpaceOnUse">
              <stop stop-color="#F0ABFC" />
              <stop offset="0.5" stop-color="#C026D3" />
              <stop offset="1" stop-color="#6D28D9" />
            </linearGradient>
          </defs>
          <path d="M34 12 14 50 34 88" [attr.stroke]="'url(#' + leftGradientId + ')'" stroke-width="8" stroke-linecap="round" stroke-linejoin="round" />
          <path d="M66 12 86 50 66 88" [attr.stroke]="'url(#' + rightGradientId + ')'" stroke-width="8" stroke-linecap="round" stroke-linejoin="round" />
          <rect x="41" y="33" width="18" height="7" rx="3.5" fill="#0F172A" />
          <rect x="32" y="46.5" width="36" height="7" rx="3.5" fill="#9333EA" />
          <rect x="37" y="60" width="26" height="7" rx="3.5" fill="#2563EB" />
        </svg>
      </div>

      @if (wordmark()) {
        <div class="leading-tight">
          <span [class]="wordmarkTextClasses()" [style.font-size.rem]="size() * 0.125">
            StackKit<span class="font-normal opacity-75"> Labs</span>
          </span>
          <span [class]="subtitleClasses()" [style.font-size.rem]="size() * 0.08">ERP Platform</span>
        </div>
      }
    </div>
  `,
})
export class BrandLogoComponent {
  size = input(9);
  wordmark = input(false);
  chip = input(true);
  /** Text color for the wordmark — 'light' for dark/colored backgrounds, 'dark' for surface backgrounds. */
  tone = input<'light' | 'dark'>('dark');

  private readonly id = `bl${instanceCounter++}`;
  readonly leftGradientId = `${this.id}-left`;
  readonly rightGradientId = `${this.id}-right`;

  chipClasses(): string {
    return 'flex items-center justify-center rounded-xl bg-white p-1.5 shadow-[var(--shadow-xs)]';
  }

  wordmarkTextClasses(): string {
    const base = 'block font-extrabold tracking-tight';
    return this.tone() === 'light' ? `${base} text-white` : `${base} text-fg`;
  }

  subtitleClasses(): string {
    const base = 'block font-semibold uppercase tracking-wider';
    return this.tone() === 'light' ? `${base} text-white/55` : `${base} text-fg-muted`;
  }
}
