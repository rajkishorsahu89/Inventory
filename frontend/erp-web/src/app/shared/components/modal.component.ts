import { Component, OnDestroy, OnInit, input, output } from '@angular/core';
import { IconComponent, IconName } from './icon.component';

@Component({
  selector: 'app-modal',
  standalone: true,
  imports: [IconComponent],
  template: `
    <div
      class="fixed inset-0 z-50 flex items-center justify-center p-4"
      role="dialog"
      [attr.aria-modal]="true"
      [attr.aria-label]="title()"
    >
      <!-- Backdrop -->
      <div
        class="absolute inset-0 bg-black/50 backdrop-blur-sm transition-opacity duration-200"
        (click)="close.emit()"
      ></div>

      <!-- Panel -->
      <div
        class="relative z-10 w-full max-h-[90vh] overflow-y-auto rounded-2xl border border-border bg-surface shadow-[var(--shadow-lg)] transition-all duration-200"
        [style.maxWidth]="maxWidth()"
      >
        <!-- Header -->
        <div class="flex items-center justify-between border-b border-border px-6 py-4">
          <div class="flex items-center gap-3">
            @if (icon()) {
              <span class="flex size-8 shrink-0 items-center justify-center rounded-lg bg-primary-bg text-primary">
                <app-icon [name]="icon()!" [size]="4" />
              </span>
            }
            <div>
              <h2 class="text-sm font-semibold text-fg">{{ title() }}</h2>
              @if (subtitle()) {
                <p class="text-xs text-fg-muted">{{ subtitle() }}</p>
              }
            </div>
          </div>
          <button
            type="button"
            (click)="close.emit()"
            class="flex size-8 shrink-0 items-center justify-center rounded-lg text-fg-muted transition-colors hover:bg-surface-hover hover:text-fg"
            aria-label="Close"
          >
            <app-icon name="x" [size]="4" />
          </button>
        </div>

        <!-- Body -->
        <div class="px-6 pb-6 pt-5">
          <ng-content />
        </div>
      </div>
    </div>
  `,
})
export class ModalComponent implements OnInit, OnDestroy {
  title = input.required<string>();
  subtitle = input('');
  icon = input<IconName | undefined>(undefined);
  maxWidth = input('560px');

  close = output<void>();

  private readonly onKeydown = (e: KeyboardEvent) => {
    if (e.key === 'Escape') this.close.emit();
  };

  ngOnInit(): void {
    document.addEventListener('keydown', this.onKeydown);
    document.body.style.overflow = 'hidden';
  }

  ngOnDestroy(): void {
    document.removeEventListener('keydown', this.onKeydown);
    document.body.style.overflow = '';
  }
}
