import { Component, input } from '@angular/core';
import { IconComponent, IconName } from './icon.component';

export type StatTone = 'primary' | 'accent' | 'success' | 'warning';
export type TrendTone = 'up' | 'warning' | 'flat';

export interface StatTrend {
  text: string;
  tone: TrendTone;
}

@Component({
  selector: 'app-stat-card',
  standalone: true,
  imports: [IconComponent],
  template: `
    <div class="rounded-2xl border border-border/70 bg-surface p-5 shadow-[var(--shadow-card)] transition-shadow duration-200 hover:shadow-[var(--shadow-card-hover)]">
      <div class="flex items-start justify-between">
        <p class="text-sm text-fg-muted">{{ label() }}</p>
        <div [class]="iconWrapClasses()">
          <app-icon [name]="icon()" [size]="4" />
        </div>
      </div>
      <p class="mt-3 text-2xl font-bold tracking-tight text-fg">{{ value() }}</p>
      @if (trend(); as t) {
        <div class="mt-2.5 flex items-center gap-1.5 text-xs">
          <span [class]="trendPillClasses(t.tone)">{{ t.text }}</span>
          @if (hint()) {
            <span class="text-fg-subtle">{{ hint() }}</span>
          }
        </div>
      } @else if (hint()) {
        <p class="mt-1 text-xs text-fg-subtle">{{ hint() }}</p>
      }
    </div>
  `,
})
export class StatCardComponent {
  label = input.required<string>();
  value = input.required<string | number>();
  hint = input<string>('');
  icon = input.required<IconName>();
  tone = input<StatTone>('primary');
  trend = input<StatTrend | null>(null);

  // Solid, saturated badges (white icon on a fully-colored square) rather than a
  // soft tint — the enterprise-dashboard look this stat card is following uses a
  // vivid color per card as the primary visual anchor of the row, not a subtle
  // accent, so a light tint here would read as flat next to a chart in the same tone.
  private readonly tones: Record<StatTone, string> = {
    primary: 'bg-primary text-white',
    accent: 'bg-accent text-white',
    success: 'bg-success text-white',
    warning: 'bg-warning text-white',
  };

  private readonly trendTones: Record<TrendTone, string> = {
    up: 'bg-success-bg text-success',
    warning: 'bg-warning-bg text-warning',
    flat: 'bg-surface-hover text-fg-subtle',
  };

  iconWrapClasses(): string {
    return `flex size-10 shrink-0 items-center justify-center rounded-xl shadow-[var(--shadow-xs)] ${this.tones[this.tone()]}`;
  }

  trendPillClasses(tone: TrendTone): string {
    return `rounded-md px-1.5 py-0.5 font-semibold ${this.trendTones[tone]}`;
  }
}
