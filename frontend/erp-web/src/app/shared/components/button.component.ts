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
    'inline-flex items-center justify-center gap-2 rounded-lg px-3.5 py-2 text-sm font-medium transition-colors disabled:opacity-50 disabled:cursor-not-allowed';

  private readonly variants: Record<ButtonVariant, string> = {
    primary: 'bg-primary text-primary-fg hover:bg-primary-hover',
    secondary: 'bg-surface border border-border text-fg hover:bg-surface-hover',
    danger: 'bg-danger text-white hover:opacity-90',
    ghost: 'text-fg-muted hover:bg-surface-hover hover:text-fg',
  };

  classes(): string {
    return `${this.base} ${this.variants[this.variant()]}`;
  }
}
