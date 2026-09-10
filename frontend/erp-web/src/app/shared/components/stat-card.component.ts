import { Component, input } from '@angular/core';
import { IconComponent, IconName } from './icon.component';

export type StatTone = 'primary' | 'accent' | 'success' | 'warning';

@Component({
  selector: 'app-stat-card',
  standalone: true,
  imports: [IconComponent],
  template: `
    <div class="rounded-xl border border-border bg-surface p-5 shadow-[var(--shadow-card)]">
      <div class="flex items-start justify-between">
        <div>
          <p class="text-sm text-fg-muted">{{ label() }}</p>
          <p class="mt-1.5 text-2xl font-semibold tracking-tight text-fg">{{ value() }}</p>
          @if (hint()) {
            <p class="mt-1 text-xs text-fg-subtle">{{ hint() }}</p>
          }
        </div>
        <div [class]="iconWrapClasses()">
          <app-icon [name]="icon()" [size]="5" />
        </div>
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

  private readonly tones: Record<StatTone, string> = {
    primary: 'bg-primary-bg text-primary',
    accent: 'bg-accent-bg text-accent',
    success: 'bg-success-bg text-success',
    warning: 'bg-warning-bg text-warning',
  };

  iconWrapClasses(): string {
    return `flex size-9 shrink-0 items-center justify-center rounded-lg ${this.tones[this.tone()]}`;
  }
}
