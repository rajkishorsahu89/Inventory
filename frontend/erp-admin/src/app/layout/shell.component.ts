import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './shell.component.html',
})
export class ShellComponent {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly navItems = [
    { label: 'Dashboard', link: '/dashboard', icon: '◈', exact: true },
    { label: 'Organisations', link: '/organisations', icon: '⊞', exact: false },
    { label: 'Audit Log', link: '/audit-log', icon: '◎', exact: false },
    { label: 'Staff', link: '/staff', icon: '◉', exact: false },
  ];

  logout(): void {
    this.auth.logout();
    this.router.navigateByUrl('/login');
  }
}
