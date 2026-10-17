import { Component, computed, input } from '@angular/core';

export type BadgeTone = 'neutral' | 'success' | 'danger' | 'warning' | 'primary';

@Component({
  selector: 'app-badge',
  standalone: true,
  templateUrl: './badge.component.html',
})
export class BadgeComponent {
  tone = input<BadgeTone>('neutral');

  private readonly tones: Record<BadgeTone, string> = {
    neutral: 'bg-surface-hover text-fg-muted ring-1 ring-inset ring-border',
    success: 'bg-success-bg text-success ring-1 ring-inset ring-success/15',
    danger: 'bg-danger-bg text-danger ring-1 ring-inset ring-danger/15',
    warning: 'bg-warning-bg text-warning ring-1 ring-inset ring-warning/15',
    primary: 'bg-primary/10 text-primary ring-1 ring-inset ring-primary/15',
  };

  classes = computed(
    () => `inline-flex items-center rounded-full px-2.5 py-0.5 text-[11px] font-semibold ${this.tones[this.tone()]}`
  );
}
