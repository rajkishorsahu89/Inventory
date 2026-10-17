import { Component, input } from '@angular/core';
import { IconComponent, IconName } from './icon.component';

@Component({
  selector: 'app-empty-state',
  standalone: true,
  imports: [IconComponent],
  template: `
    <div class="flex flex-col items-center justify-center px-6 py-16 text-center">
      <div class="flex size-14 items-center justify-center rounded-2xl bg-gradient-to-br from-primary-bg to-surface-hover text-primary ring-1 ring-inset ring-border">
        <app-icon [name]="icon()" [size]="6" />
      </div>
      <p class="mt-4 text-[13px] font-semibold text-fg">{{ title() }}</p>
      @if (description()) {
        <p class="mt-1.5 max-w-sm text-[13px] leading-relaxed text-fg-muted">{{ description() }}</p>
      }
      <div class="mt-5">
        <ng-content />
      </div>
    </div>
  `,
})
export class EmptyStateComponent {
  icon = input<IconName>('inbox');
  title = input.required<string>();
  description = input<string>('');
}
