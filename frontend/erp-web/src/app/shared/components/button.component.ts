import { Component, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'danger' | 'ghost';

@Component({
  selector: 'app-button',
  standalone: true,
  templateUrl: './button.component.html',
})
export class ButtonComponent {
  variant = input<ButtonVariant>('primary');
  type = input<'button' | 'submit'>('button');
  disabled = input(false);
  loading = input(false);

  private readonly base =
    'inline-flex items-center justify-center gap-2 rounded-xl px-3.5 py-2 text-sm font-medium ' +
    'transition-all duration-150 ease-out active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed disabled:active:scale-100 ' +
    'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-offset-2 focus-visible:ring-offset-bg';

  // Primary/danger get a matching colored shadow that deepens on hover — the
  // "glow" that reads as depth without a heavy border; secondary/ghost stay flat
  // until interacted with, so the one primary action per view still stands out.
  private readonly variants: Record<ButtonVariant, string> = {
    primary: 'bg-ink text-ink-fg shadow-[var(--shadow-button)] hover:bg-ink-hover hover:-translate-y-px',
    secondary: 'bg-surface border border-border text-fg shadow-[var(--shadow-xs)] hover:bg-surface-hover hover:border-border-strong',
    danger: 'bg-danger text-white shadow-[var(--shadow-button)] hover:opacity-90 hover:-translate-y-px',
    ghost: 'text-fg-muted hover:bg-surface-hover hover:text-fg',
  };

  classes(): string {
    return `${this.base} ${this.variants[this.variant()]}`;
  }
}
