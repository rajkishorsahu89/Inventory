import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

@Injectable({ providedIn: 'root' })
export class UserPermissionsStore {
  private readonly http = inject(HttpClient);

  private readonly loaded = signal(false);
  private readonly codes = signal<string[]>([]);
  private loadPromise: Promise<void> | null = null;

  async ensureLoaded(): Promise<void> {
    if (this.loaded()) return;
    this.loadPromise ??= this.load();
    await this.loadPromise;
  }

  // Reads the signal — reactive in templates and computed() calls.
  hasPermission(code: string): boolean {
    const list = this.codes();
    return list.includes('*') || list.includes(code);
  }

  hasAny(codes: string[]): boolean {
    const list = this.codes();
    return list.includes('*') || codes.some((c) => list.includes(c));
  }

  // Returns true only when the user's entire permission set is exactly
  // ['Attendance.CheckIn'] — the kiosk role.
  isKioskOnly(): boolean {
    const list = this.codes();
    return list.length === 1 && list[0] === 'Attendance.CheckIn';
  }

  // Clears cached permissions — call after the user's role changes.
  invalidate(): void {
    this.loaded.set(false);
    this.loadPromise = null;
    this.codes.set([]);
  }

  private async load(): Promise<void> {
    try {
      const perms = await firstValueFrom(
        this.http.get<string[]>(`${API_BASE_URL}/api/me/permissions`),
      );
      this.codes.set(perms);
      this.loaded.set(true);
    } catch (err) {
      this.loadPromise = null;
      throw err;
    }
  }
}
