import { Component, inject } from '@angular/core';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { ToastService, ToastTone } from './toast.service';

interface ToneConfig {
  bar: string;
  bg: string;
  border: string;
  icon: IconName;
  iconClass: string;
}

const TONE: Record<ToastTone, ToneConfig> = {
  success: {
    bar: 'bg-success',
    bg: 'bg-surface',
    border: 'border-success/30',
    icon: 'check-circle',
    iconClass: 'text-success',
  },
  error: {
    bar: 'bg-danger',
    bg: 'bg-surface',
    border: 'border-danger/30',
    icon: 'x-circle',
    iconClass: 'text-danger',
  },
  warning: {
    bar: 'bg-warning',
    bg: 'bg-surface',
    border: 'border-warning/30',
    icon: 'alert-circle',
    iconClass: 'text-warning',
  },
  info: {
    bar: 'bg-primary',
    bg: 'bg-surface',
    border: 'border-primary/30',
    icon: 'bell',
    iconClass: 'text-primary',
  },
};

@Component({
  selector: 'app-toast-host',
  standalone: true,
  imports: [IconComponent],
  template: `
    <div class="pointer-events-none fixed right-4 top-4 z-[100] flex flex-col gap-2 w-80">
      @for (toast of toastService.toasts(); track toast.id) {
        @let cfg = tone(toast.tone);
        <div [class]="'animate-toast-in pointer-events-auto relative overflow-hidden rounded-md border shadow-[var(--shadow-raised)] ' + cfg.bg + ' ' + cfg.border">
          <!-- left accent bar -->
          <span [class]="'absolute inset-y-0 left-0 w-[3px] ' + cfg.bar"></span>

          <div class="flex items-start gap-2.5 pl-4 pr-2.5 py-3">
            <app-icon [name]="cfg.icon" [size]="4" [class]="'mt-px shrink-0 ' + cfg.iconClass" />
            <p class="flex-1 text-[13px] font-medium leading-snug text-fg">{{ toast.message }}</p>
            <button type="button" (click)="toastService.dismiss(toast.id)"
              class="mt-px shrink-0 rounded p-0.5 text-fg-muted transition-colors hover:bg-black/8 hover:text-fg">
              <app-icon name="x" [size]="3.5" />
            </button>
          </div>
        </div>
      }
    </div>
  `,
})
export class ToastHostComponent {
  protected readonly toastService = inject(ToastService);

  tone(t: ToastTone): ToneConfig {
    return TONE[t];
  }
}
