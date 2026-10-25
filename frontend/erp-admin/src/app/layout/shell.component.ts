import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet, NavigationEnd } from '@angular/router';
import { filter } from 'rxjs/operators';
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

  isDark = false;
  pageTitle = 'Dashboard';

  private readonly pageTitles: Record<string, string> = {
    '/dashboard': 'Dashboard',
    '/organisations': 'Organisations',
    '/audit-log': 'Audit Log',
    '/staff': 'Staff',
    '/account/change-password': 'Change Password',
  };

  constructor() {
    const root = document.documentElement;
    const saved = (() => { try { return localStorage.getItem('theme'); } catch { return null; } })();
    if (saved === 'dark') {
      this.isDark = true;
      root.classList.add('dark'); root.classList.remove('light');
    } else if (saved === 'light') {
      this.isDark = false;
      root.classList.add('light'); root.classList.remove('dark');
    } else {
      this.isDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
    }

    this.router.events
      .pipe(filter(e => e instanceof NavigationEnd))
      .subscribe((e: NavigationEnd) => {
        const match = Object.keys(this.pageTitles).find(k => e.urlAfterRedirects.startsWith(k));
        this.pageTitle = match ? this.pageTitles[match] : 'Admin';
      });
  }

  toggleTheme(): void {
    this.isDark = !this.isDark;
    const root = document.documentElement;
    if (this.isDark) {
      root.classList.add('dark'); root.classList.remove('light');
    } else {
      root.classList.add('light'); root.classList.remove('dark');
    }
    try { localStorage.setItem('theme', this.isDark ? 'dark' : 'light'); } catch {}
  }

  logout(): void {
    this.auth.logout();
    this.router.navigateByUrl('/login');
  }
}
