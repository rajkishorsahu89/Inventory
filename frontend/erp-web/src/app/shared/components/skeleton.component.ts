import { Component, input } from '@angular/core';

@Component({
  selector: 'app-skeleton',
  standalone: true,
  template: `
    <div class="animate-pulse space-y-3 p-5">
      @for (row of rowsArray(); track $index) {
        <div class="h-4 rounded bg-surface-hover" [style.width.%]="$index % 3 === 0 ? 60 : 100"></div>
      }
    </div>
  `,
})
export class SkeletonComponent {
  rows = input(3);

  rowsArray(): number[] {
    return Array.from({ length: this.rows() });
  }
}
