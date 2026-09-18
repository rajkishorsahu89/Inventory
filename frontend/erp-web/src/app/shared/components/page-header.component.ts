import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from './badge.component';
import { IconComponent } from './icon.component';

export interface Breadcrumb {
  label: string;
  routerLink?: string;
}

@Component({
  selector: 'app-page-header',
  standalone: true,
  imports: [RouterLink, BadgeComponent, IconComponent],
  templateUrl: './page-header.component.html',
})
export class PageHeaderComponent {
  breadcrumbs = input<Breadcrumb[]>([]);
  title = input.required<string>();
  subtitle = input('');
  badge = input('');
  // Defaults to 'warning' — every existing caller relies on that today (e.g. the
  // biometric device form's "Not saved" badge) — so a plain informational badge
  // (a count, say) needs to opt into a different tone explicitly.
  badgeTone = input<BadgeTone>('warning');
}
