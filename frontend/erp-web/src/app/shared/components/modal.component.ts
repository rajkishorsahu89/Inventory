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
      <div class="absolute inset-0 bg-black/50" (click)="close.emit()"></div>

      <!-- Panel -->
      <div
        class="relative z-10 flex w-full flex-col rounded-lg border border-border bg-surface-raised shadow-[var(--shadow-raised)]"
        [style.maxWidth]="maxWidth()"
        style="max-height:88vh"
      >
        <!-- Header -->
        <div class="flex shrink-0 items-start justify-between gap-3 border-b border-border px-[22px] pb-3.5 pt-[18px]">
          <div>
            @if (subtitle()) {
              <p class="mb-1 text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">{{ subtitle() }}</p>
            }
            <h2 class="text-[17px] font-bold leading-tight text-fg">{{ title() }}</h2>
          </div>
          <button
            type="button"
            (click)="close.emit()"
            class="flex size-7 shrink-0 items-center justify-center rounded text-fg-muted transition-colors hover:bg-surface-hover hover:text-fg"
            aria-label="Close"
          >
            <app-icon name="x" [size]="4" />
          </button>
        </div>

        <!-- Body -->
        <div class="min-h-0 flex-1 overflow-y-auto px-[22px] py-[18px]">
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
