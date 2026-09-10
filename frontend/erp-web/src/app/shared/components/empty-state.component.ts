import { Component, input } from '@angular/core';
import { IconComponent, IconName } from './icon.component';

@Component({
  selector: 'app-empty-state',
  standalone: true,
  imports: [IconComponent],
  template: `
    <div class="flex flex-col items-center justify-center px-6 py-14 text-center">
      <div class="flex size-12 items-center justify-center rounded-full bg-surface-hover text-fg-subtle">
        <app-icon [name]="icon()" [size]="6" />
      </div>
      <p class="mt-4 text-sm font-medium text-fg">{{ title() }}</p>
      @if (description()) {
        <p class="mt-1 max-w-sm text-sm text-fg-muted">{{ description() }}</p>
      }
      <div class="mt-4">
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
