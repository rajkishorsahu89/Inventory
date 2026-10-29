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
    <div class="overflow-hidden rounded-[5px] border border-border bg-surface p-5 shadow-[var(--shadow-card)] transition-shadow duration-200 hover:shadow-[var(--shadow-card-hover)]">
      <div class="flex items-start justify-between">
        <p class="text-[11px] font-bold uppercase tracking-[.6px] text-fg-muted">{{ label() }}</p>
        <div [class]="iconWrapClasses()">
          <app-icon [name]="icon()" [size]="4" />
        </div>
      </div>
      <p class="mt-3 min-w-0 truncate text-[22px] font-bold tracking-tight text-fg" [title]="value().toString()">{{ value() }}</p>
      <div class="mt-2.5 flex min-h-[1.125rem] items-center gap-1.5 text-[11px]">
        @if (trend(); as t) {
          <span [class]="trendPillClasses(t.tone)">{{ t.text }}</span>
        }
        @if (hint()) {
          <span class="text-fg-subtle">{{ hint() }}</span>
        }
      </div>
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
    return `flex size-9 shrink-0 items-center justify-center rounded-md ${this.tones[this.tone()]}`;
  }

  trendPillClasses(tone: TrendTone): string {
    return `rounded-md px-1.5 py-0.5 font-semibold ${this.trendTones[tone]}`;
  }
}
