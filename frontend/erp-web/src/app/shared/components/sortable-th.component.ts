import { Component, HostListener, computed, input, output } from '@angular/core';
import { IconComponent } from './icon.component';

export interface SortState {
  key: string;
  direction: 'asc' | 'desc';
}

// A real <th> (selector matches th[appSortableTh], not a wrapper element) so
// the table stays valid, accessible markup — this just layers click-to-sort
// behavior and a direction indicator onto it. The click handler lives on the
// host <th> itself (not a narrower inner button) so the whole cell is
// clickable, not just the label text. Usage:
//   <th appSortableTh="name" [currentSort]="sort()" (sortChange)="onSort($event)">Name</th>
@Component({
  selector: 'th[appSortableTh]',
  standalone: true,
  imports: [IconComponent],
  template: `
    <span class="inline-flex items-center gap-1 hover:text-fg">
      <ng-content />
      @if (isActive()) {
        <app-icon [name]="direction() === 'asc' ? 'chevron-up' : 'chevron-down'" [size]="3" class="text-fg" />
      } @else {
        <app-icon name="sort" [size]="3" class="text-fg-subtle opacity-0 transition-opacity group-hover:opacity-100" />
      }
    </span>
  `,
  host: {
    class: 'group cursor-pointer select-none',
    role: 'button',
    tabindex: '0',
  },
})
export class SortableThComponent {
  sortKey = input.required<string>({ alias: 'appSortableTh' });
  currentSort = input<SortState | null>(null);
  sortChange = output<SortState>();

  isActive = computed(() => this.currentSort()?.key === this.sortKey());
  direction = computed(() => this.currentSort()?.direction ?? 'asc');

  @HostListener('click')
  @HostListener('keydown.enter')
  toggle(): void {
    const key = this.sortKey();
    const current = this.currentSort();
    const nextDirection: 'asc' | 'desc' = current?.key === key && current.direction === 'asc' ? 'desc' : 'asc';
    this.sortChange.emit({ key, direction: nextDirection });
  }
}
