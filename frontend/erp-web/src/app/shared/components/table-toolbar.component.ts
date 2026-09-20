import { Component, input, model } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { IconComponent } from './icon.component';

// One visually-cohesive bar for a list page's search + filters, instead of a
// bare search <input> sitting next to an unrelated-looking filter control
// (the pattern every list page had before this). Anything projected via
// <ng-content> — a status segmented control, a department <app-select>, etc
// — renders inline with the search box inside the same bordered bar.
@Component({
  selector: 'app-table-toolbar',
  standalone: true,
  imports: [FormsModule, IconComponent],
  templateUrl: './table-toolbar.component.html',
})
export class TableToolbarComponent {
  searchPlaceholder = input('Search…');
  searchValue = model<string>('');
  resultCount = input<number | null>(null);
}
