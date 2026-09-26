import { Component, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'danger' | 'ghost';
export type ButtonSize = 'md' | 'lg';

@Component({
  selector: 'app-button',
  standalone: true,
  templateUrl: './button.component.html',
})
export class ButtonComponent {
  variant = input<ButtonVariant>('primary');
  // 'lg' is for a page's one hero-level call to action (landing page, empty
  // states) — everywhere else (forms, toolbars, tables) stays 'md'.
  size = input<ButtonSize>('md');
  type = input<'button' | 'submit'>('button');
  disabled = input(false);
  loading = input(false);
  // Puts w-full on the actual <button> itself — a class on the host tag
  // (<app-button class="w-full">) does nothing, since the inner <button> is
  // inline-flex (shrink-to-fit) regardless of the host's own box.
  fullWidth = input(false);

  private readonly base =
    'inline-flex items-center justify-center gap-2 rounded-xl font-medium ' +
    'transition-all duration-150 ease-out active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed disabled:active:scale-100 ' +
    'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-offset-2 focus-visible:ring-offset-bg';

  private readonly sizes: Record<ButtonSize, string> = {
    md: 'px-3.5 py-2 text-sm',
    lg: 'px-6 py-3 text-base',
  };

  // Primary is a soft/outlined button — a light brand-color tint with a
  // matching border, not a solid fill — so a form's Save/Add action reads as
  // the intentional one without the heavier "solid black button" look; danger
  // stays a solid fill since a destructive action (Discard/Reject) benefits
  // from standing out more, not less.
  private readonly variants: Record<ButtonVariant, string> = {
    primary: 'bg-primary-bg text-primary border border-primary/25 shadow-[var(--shadow-xs)] hover:bg-primary/15 hover:border-primary/45',
    secondary: 'bg-surface border border-border text-fg shadow-[var(--shadow-xs)] hover:bg-surface-hover hover:border-border-strong',
    danger: 'bg-danger text-white shadow-[var(--shadow-button)] hover:opacity-90 hover:-translate-y-px',
    ghost: 'text-fg-muted hover:bg-surface-hover hover:text-fg',
  };

  classes(): string {
    const width = this.fullWidth() ? 'w-full' : '';
    return `${this.base} ${this.sizes[this.size()]} ${this.variants[this.variant()]} ${width}`;
  }
}
