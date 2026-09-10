import { Component } from '@angular/core';

@Component({
  selector: 'app-card',
  standalone: true,
  templateUrl: './card.component.html',
  // Without this, <app-card> has no defined display and browsers default
  // unknown elements to inline — stacking multiple cards then relies on
  // incidental block-formatting from their block-level content instead of a
  // real box model, which shows up as inconsistent gaps between cards.
  host: { class: 'block' },
})
export class CardComponent {}
