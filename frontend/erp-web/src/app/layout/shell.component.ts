import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { ThemeService } from '../core/theme/theme.service';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './shell.component.html',
})
export class ShellComponent {
  protected readonly auth = inject(AuthService);
  protected readonly theme = inject(ThemeService);
  private readonly router = inject(Router);

  profileMenuOpen = signal(false);
  settingsNotice = signal(false);

  toggleProfileMenu(): void {
    this.profileMenuOpen.update((open) => !open);
  }

  closeProfileMenu(): void {
    this.profileMenuOpen.set(false);
  }

  // No profile/settings page exists yet — surfacing that honestly rather than
  // linking somewhere that 404s or silently doing nothing.
  openSettings(): void {
    this.settingsNotice.set(true);
    setTimeout(() => this.settingsNotice.set(false), 3000);
    this.closeProfileMenu();
  }

  logout(): void {
    this.auth.logout();
    this.closeProfileMenu();
    this.router.navigate(['/signup']);
  }
}
