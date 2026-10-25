import { Component } from '@angular/core';

@Component({
  selector: 'app-card',
  standalone: true,
  template: `<div class="rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)]"><ng-content /></div>`,
})
export class CardComponent {}
