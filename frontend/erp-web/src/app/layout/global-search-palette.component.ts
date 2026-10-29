import { Component, ElementRef, HostListener, ViewChild, effect, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { IconComponent } from '../shared/components/icon.component';
import { GlobalSearchStore } from '../core/search/global-search.store';

// Rendered as a sibling of the whole shell layout, not nested inside <header>
// — see the writeup on GlobalSearchStore and on the notifications panel below
// for why a fixed-positioned overlay can't live inside that backdrop-blur-sm
// header.
@Component({
  selector: 'app-global-search-palette',
  standalone: true,
  imports: [FormsModule, IconComponent],
  templateUrl: './global-search-palette.component.html',
})
export class GlobalSearchPaletteComponent {
  protected readonly store = inject(GlobalSearchStore);

  @ViewChild('searchInput') private searchInputRef?: ElementRef<HTMLInputElement>;

  constructor() {
    effect(() => {
      if (this.store.focusRequested() === 0) return;
      setTimeout(() => this.searchInputRef?.nativeElement.focus(), 0);
    });
  }

  @HostListener('document:keydown', ['$event'])
  onDocumentKeydown(event: KeyboardEvent): void {
    if ((event.ctrlKey || event.metaKey) && event.key === 'k') {
      event.preventDefault();
      if (this.store.open()) {
        this.store.close();
      } else {
        this.store.openPalette();
      }
    }
  }
}
