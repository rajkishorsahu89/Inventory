import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { IconComponent, IconName } from '../shared/components/icon.component';
import { SearchResult, SearchResultType, SearchService } from '../core/search/search.service';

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

@Component({
  selector: 'app-global-search',
  standalone: true,
  imports: [FormsModule, IconComponent],
  templateUrl: './global-search.component.html',
})
export class GlobalSearchComponent {
  private readonly searchService = inject(SearchService);
  private readonly router = inject(Router);
  private debounceHandle?: ReturnType<typeof setTimeout>;
  private latestQuery = '';

  query = '';
  open = signal(false);
  loading = signal(false);
  results = signal<SearchResult[]>([]);

  onQueryChange(): void {
    if (this.debounceHandle) clearTimeout(this.debounceHandle);

    const term = this.query.trim();
    if (term.length < MIN_QUERY_LENGTH) {
      this.results.set([]);
      this.open.set(term.length > 0);
      return;
    }

    this.debounceHandle = setTimeout(() => this.runSearch(term), DEBOUNCE_MS);
  }

  private async runSearch(term: string): Promise<void> {
    this.latestQuery = term;
    this.loading.set(true);
    this.open.set(true);
    try {
      const results = await this.searchService.search(term);
      // A slower earlier request landing after a faster later one would otherwise
      // clobber what's on screen with stale results.
      if (term !== this.latestQuery) return;
      this.results.set(results);
    } catch {
      this.results.set([]);
    } finally {
      if (term === this.latestQuery) this.loading.set(false);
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
  }
}
