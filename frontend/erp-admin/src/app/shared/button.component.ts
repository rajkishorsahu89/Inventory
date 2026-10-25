import { Component, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'danger' | 'ghost';
export type ButtonSize = 'md' | 'lg';

@Component({
  selector: 'app-button',
  standalone: true,
  template: `
    <button [type]="type()" [disabled]="disabled() || loading()" [class]="classes()">
      @if (loading()) {
        <span class="inline-block size-3.5 animate-spin rounded-full border-2 border-current border-t-transparent"></span>
      }
      <ng-content />
    </button>
  `,
})
export class ButtonComponent {
  variant  = input<ButtonVariant>('primary');
  size     = input<ButtonSize>('md');
  type     = input<'button' | 'submit'>('button');
  disabled = input(false);
  loading  = input(false);
  fullWidth = input(false);

  private readonly base =
    'inline-flex items-center justify-center gap-1.5 rounded-[3px] font-semibold ' +
    'transition-colors duration-100 disabled:opacity-40 disabled:cursor-not-allowed ' +
    'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-offset-1 focus-visible:ring-offset-bg';

  private readonly sizes: Record<ButtonSize, string> = {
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
    return `${this.base} ${this.sizes[this.size()]} ${this.variants[this.variant()]} ${this.fullWidth() ? 'w-full' : ''}`;
  }
}
