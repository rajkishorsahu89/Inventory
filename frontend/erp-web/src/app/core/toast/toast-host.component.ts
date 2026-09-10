import { Component, inject } from '@angular/core';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService, ToastTone } from './toast.service';

const TONE_CLASSES: Record<ToastTone, string> = {
  success: 'border-success/20 bg-success-bg text-success',
  error: 'border-danger/20 bg-danger-bg text-danger',
  info: 'border-border bg-surface text-fg',
};

@Component({
  selector: 'app-toast-host',
  standalone: true,
  imports: [IconComponent],
  template: `
    <div class="pointer-events-none fixed right-4 top-4 z-[100] flex flex-col gap-2">
      @for (toast of toastService.toasts(); track toast.id) {
        <div
          [class]="'animate-toast-in pointer-events-auto flex items-center gap-2.5 rounded-lg border px-4 py-2.5 text-sm font-medium shadow-[var(--shadow-raised)] ' + toneClass(toast.tone)"
        >
          @if (toast.tone === 'success') {
            <app-icon name="check-circle" [size]="4" />
          } @else if (toast.tone === 'error') {
            <app-icon name="x-circle" [size]="4" />
          }
          {{ toast.message }}
        </div>
      }
    </div>
  `,
})
export class ToastHostComponent {
  protected readonly toastService = inject(ToastService);

  toneClass(tone: ToastTone): string {
    return TONE_CLASSES[tone];
  }
}
