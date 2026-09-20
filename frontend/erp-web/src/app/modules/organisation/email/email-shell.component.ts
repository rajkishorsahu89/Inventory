import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { IconComponent, IconName } from '../../../shared/components/icon.component';

interface EmailSubNavItem {
  label: string;
  routerLink: string;
  icon: IconName;
}

const SUB_NAV: EmailSubNavItem[] = [
  { label: 'Communications', routerLink: '/organisation/email/communications', icon: 'inbox' },
  { label: 'Email Queue', routerLink: '/organisation/email/queue', icon: 'refresh' },
  { label: 'Email Accounts', routerLink: '/organisation/email/accounts', icon: 'users' },
  { label: 'Email Templates', routerLink: '/organisation/email/templates', icon: 'file-text' },
];

// Frappe-style workspace shell: a local submenu scoped to Email's own
// sub-pages (each a real, bookmarkable route with its own component) rather
// than in-page tab state — separate from the global Organization sidebar,
// same "switch into a workspace" pattern as the reference design.
@Component({
  selector: 'app-email-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet, IconComponent],
  templateUrl: './email-shell.component.html',
})
export class EmailShellComponent {
  readonly subNav = SUB_NAV;
}
