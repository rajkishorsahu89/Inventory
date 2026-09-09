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
    neutral: 'bg-surface-hover text-fg-muted',
    success: 'bg-success-bg text-success',
    danger: 'bg-danger-bg text-danger',
    warning: 'bg-warning-bg text-warning',
    primary: 'bg-primary/10 text-primary',
  };

  classes = computed(
    () => `inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${this.tones[this.tone()]}`
  );
}
