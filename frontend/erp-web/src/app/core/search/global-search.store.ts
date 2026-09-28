import { Injectable, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { IconName } from '../../shared/components/icon.component';
import { SearchResult, SearchResultType, SearchService } from './search.service';

const DEBOUNCE_MS = 300;
const MIN_QUERY_LENGTH = 2;

const TYPE_ICONS: Record<SearchResultType, IconName> = {
  Employee: 'user-circle',
  Lead: 'target',
  Contact: 'users',
  Opportunity: 'banknote',
};

const TYPE_ROUTES: Record<SearchResultType, (id: string) => string[]> = {
  Employee: (id) => ['/hr/employees', id],
  Lead: (id) => ['/crm/leads', id],
  Contact: (id) => ['/crm/contacts', id, 'edit'],
  Opportunity: (id) => ['/crm/opportunities', id],
};

// Shared state behind the header's search trigger and its palette modal — split
// into two components (see GlobalSearchComponent / GlobalSearchPaletteComponent)
// because the trigger lives inside the header, which has backdrop-blur-sm, and
// backdrop-filter creates a new containing block for position:fixed descendants.
// A fixed-positioned modal nested inside that header would be trapped in its
// 64px-tall box instead of covering the viewport (see the same writeup on the
// notifications panel in shell.component.html). The modal is rendered as a
// sibling of the whole shell instead, so this store is what lets both pieces
// share one source of truth.
@Injectable({ providedIn: 'root' })
export class GlobalSearchStore {
  private readonly searchService = inject(SearchService);
  private readonly router = inject(Router);
  private debounceHandle?: ReturnType<typeof setTimeout>;
  private latestQuery = '';

  readonly minQueryLength = MIN_QUERY_LENGTH;

  query = '';
  open = signal(false);
  loading = signal(false);
  results = signal<SearchResult[]>([]);
  activeIndex = signal(0);
  focusRequested = signal(0);

  openPalette(): void {
    this.open.set(true);
    this.focusRequested.update((n) => n + 1);
  }

  onQueryChange(): void {
    this.activeIndex.set(0);
    if (this.debounceHandle) clearTimeout(this.debounceHandle);

    const term = this.query.trim();
    if (term.length < MIN_QUERY_LENGTH) {
      this.results.set([]);
      return;
    }

    this.debounceHandle = setTimeout(() => this.runSearch(term), DEBOUNCE_MS);
  }

  private async runSearch(term: string): Promise<void> {
    this.latestQuery = term;
    this.loading.set(true);
    try {
      const results = await this.searchService.search(term);
      // A slower earlier request landing after a faster later one would otherwise
      // clobber what's on screen with stale results.
      if (term !== this.latestQuery) return;
      this.results.set(results);
      this.activeIndex.set(0);
    } catch {
      this.results.set([]);
    } finally {
      if (term === this.latestQuery) this.loading.set(false);
    }
  }

  onInputKeydown(event: KeyboardEvent): void {
    const results = this.results();
    if (event.key === 'ArrowDown') {
      event.preventDefault();
      if (results.length > 0) this.activeIndex.set((this.activeIndex() + 1) % results.length);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      if (results.length > 0) this.activeIndex.set((this.activeIndex() - 1 + results.length) % results.length);
    } else if (event.key === 'Enter') {
      event.preventDefault();
      const active = results[this.activeIndex()];
      if (active) this.select(active);
    }
  }

  iconFor(type: SearchResultType): IconName {
    return TYPE_ICONS[type];
  }

  select(result: SearchResult): void {
    this.close();
    this.router.navigate(TYPE_ROUTES[result.type](result.id));
  }

  close(): void {
    this.open.set(false);
    this.query = '';
    this.results.set([]);
    this.activeIndex.set(0);
  }
}
