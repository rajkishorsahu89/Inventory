import { Component, HostListener, inject } from '@angular/core';
import { IconComponent } from '../shared/components/icon.component';
import { GlobalSearchStore } from '../core/search/global-search.store';

// Just the header trigger button — the palette modal itself is a sibling
// component of the whole shell (see GlobalSearchPaletteComponent for why).
@Component({
  selector: 'app-global-search',
  standalone: true,
  imports: [IconComponent],
  templateUrl: './global-search.component.html',
})
export class GlobalSearchComponent {
  protected readonly store = inject(GlobalSearchStore);

  // Global Ctrl/Cmd+K opens the palette from anywhere in the app, matching the
  // familiar spotlight-search convention — not just from a click on the trigger.
  @HostListener('document:keydown', ['$event'])
  handleGlobalKeydown(event: KeyboardEvent): void {
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
      event.preventDefault();
      if (this.store.open()) this.store.close();
      else this.store.openPalette();
    } else if (event.key === 'Escape' && this.store.open()) {
      this.store.close();
    }
  }
}
