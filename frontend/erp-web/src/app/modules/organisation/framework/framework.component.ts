import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { IconComponent, IconName } from '../../../shared/components/icon.component';

interface FrameworkTile {
  label: string;
  icon: IconName;
  routerLink?: string;
}

// Mirrors a generic low-code framework's settings categories (Automation,
// Build, Data, Email, Integrations, Printing, System, Users, Website) as the
// long-term shape of this hub — built out one category at a time rather than
// all at once. Only categories with a routerLink are real; the rest render
// disabled ("Soon") until they get their own admin page, same "honest about
// what's real today" convention as the Desktop module grid's coming-soon tiles.
const TILES: FrameworkTile[] = [
  { label: 'Automation', icon: 'refresh' },
  { label: 'Build', icon: 'briefcase' },
  { label: 'Data', icon: 'file-text' },
  { label: 'Email', icon: 'inbox', routerLink: '/organisation/email' },
  { label: 'Integrations', icon: 'key' },
  { label: 'Printing', icon: 'download' },
  { label: 'System', icon: 'settings' },
  { label: 'Users', icon: 'users', routerLink: '/organisation/users' },
  { label: 'Notifications', icon: 'bell', routerLink: '/notifications/preferences' },
  { label: 'Roles', icon: 'shield', routerLink: '/organisation/roles' },
  { label: 'Website', icon: 'sitemap' },
];

@Component({
  selector: 'app-framework',
  standalone: true,
  imports: [RouterLink, IconComponent],
  templateUrl: './framework.component.html',
})
export class FrameworkComponent {
  private readonly router = inject(Router);

  readonly tiles = TILES;

  close(): void {
    this.router.navigate(['/desktop']);
  }
}
