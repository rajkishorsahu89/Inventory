import { Injectable, computed, inject, signal } from '@angular/core';
import { EntitlementService } from '../organisation/entitlement.service';
import { MODULES, ModuleDef } from './module-registry';

// Fetched once per session and shared by the shell (module switcher + nav) and the
// Home page (module tiles) so they never disagree about what this org can see, and
// so navigating between pages doesn't refetch it on every route change.
@Injectable({ providedIn: 'root' })
export class EntitledModulesStore {
  private readonly entitlementService = inject(EntitlementService);

  private readonly loaded = signal(false);
  private readonly activeCodes = signal<string[]>([]);
  private loadPromise: Promise<void> | null = null;

  readonly modules = computed<ModuleDef[]>(() => MODULES.filter((m) => this.activeCodes().includes(m.code)));

  async ensureLoaded(): Promise<void> {
    if (this.loaded()) return;
    this.loadPromise ??= this.load();
    await this.loadPromise;
  }

  invalidate(): void {
    this.loaded.set(false);
    this.loadPromise = null;
    this.activeCodes.set([]);
  }

  // A failed fetch (API briefly unreachable, etc.) must not be cached as "loaded" —
  // that would permanently leave the module list empty for the rest of the
  // session with no retry and no visible error. Only a successful fetch marks
  // this loaded; a failure clears loadPromise so the next ensureLoaded() retries,
  // and rethrows so the caller can surface it instead of silently swallowing it.
  private async load(): Promise<void> {
    try {
      this.activeCodes.set(await this.entitlementService.getActiveModules());
      this.loaded.set(true);
    } catch (err) {
      this.loadPromise = null;
      throw err;
    }
  }
}
