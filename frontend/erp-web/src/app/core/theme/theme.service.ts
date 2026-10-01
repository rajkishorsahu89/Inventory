import { Injectable, signal } from '@angular/core';

export type Theme = 'light' | 'dark';

const STORAGE_KEY = 'theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  // index.html's inline script already applied the initial class before Angular
  // bootstrapped (avoids a flash of the wrong theme) — read that same state back
  // here rather than recomputing it, so the two stay in sync.
  readonly theme = signal<Theme>(document.documentElement.classList.contains('dark') ? 'dark' : 'light');

  toggle(): void {
    this.set(this.theme() === 'dark' ? 'light' : 'dark');
  }

  set(theme: Theme): void {
    this.theme.set(theme);
    document.documentElement.classList.toggle('dark', theme === 'dark');
    document.documentElement.classList.toggle('light', theme === 'light');
    localStorage.setItem(STORAGE_KEY, theme);
  }
}
