import { Component, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'danger' | 'ghost';
export type ButtonSize = 'sm' | 'md' | 'lg';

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
    'inline-flex items-center justify-center gap-1.5 rounded-[3px] font-semibold ' +
    'transition-colors duration-100 disabled:opacity-40 disabled:cursor-not-allowed ' +
    'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-offset-1 focus-visible:ring-offset-bg';

  private readonly sizes: Record<ButtonSize, string> = {
    sm: 'px-2.5 py-1 text-[11px]',
    md: 'px-3.5 py-[7px] text-[13px]',
    lg: 'px-5 py-2.5 text-[14px]',
  };

  private readonly variants: Record<ButtonVariant, string> = {
    primary:   'bg-primary text-white border border-transparent font-bold hover:bg-primary-hover',
    secondary: 'border border-border bg-transparent text-fg hover:border-primary hover:text-primary',
    danger:    'border border-border bg-transparent text-fg-muted hover:border-danger hover:text-danger',
    ghost:     'border border-transparent bg-transparent text-fg-muted hover:border-primary hover:text-primary',
  };

  classes(): string {
    const width = this.fullWidth() ? 'w-full' : '';
    return `${this.base} ${this.sizes[this.size()]} ${this.variants[this.variant()]} ${width}`;
  }
}
