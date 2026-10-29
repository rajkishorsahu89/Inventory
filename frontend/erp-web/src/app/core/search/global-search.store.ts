import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { IconName } from '../../shared/components/icon.component';
import { SearchResult, SearchResultType, SearchService } from './search.service';

const DEBOUNCE_MS = 300;
const MIN_QUERY_LENGTH = 2;
const RECENT_STORAGE_KEY = 'erp_search_recent';
const MAX_RECENT = 5;

export interface QuickAction {
  label: string;
  icon: IconName;
  route: string[];
}

export interface RecentItem {
  label: string;
  subtitle: string;
  route: string[];
  icon: IconName;
  ts: number;
}

const QUICK_ACTIONS: QuickAction[] = [
  { label: 'New Employee', icon: 'user-plus', route: ['/hr/employees/new'] },
  { label: 'New Lead', icon: 'target', route: ['/crm/leads/new'] },
  { label: 'New Invoice', icon: 'file-text', route: ['/sales/invoices/new'] },
  { label: 'New Work Order', icon: 'clipboard-list', route: ['/maintenance/work-orders/new'] },
  { label: 'New Contract', icon: 'file-text', route: ['/contracts/new'] },
];

const TYPE_ICONS: Record<SearchResultType, IconName> = {
  Employee: 'user-circle',
  Lead: 'target',
  Contact: 'users',
  Opportunity: 'banknote',
  Contract: 'file-text',
  WorkOrder: 'clipboard-list',
  MaintenanceSchedule: 'calendar',
};

const TYPE_LABELS: Record<SearchResultType, string> = {
  Employee: 'HR',
  Lead: 'CRM',
  Contact: 'CRM',
  Opportunity: 'CRM',
  Contract: 'Contracts',
  WorkOrder: 'Maintenance',
  MaintenanceSchedule: 'Maintenance',
};

const TYPE_ROUTES: Record<SearchResultType, (id: string) => string[]> = {
  Employee: (id) => ['/hr/employees', id],
  Lead: (id) => ['/crm/leads', id],
  Contact: (id) => ['/crm/contacts', id],
  Opportunity: (id) => ['/crm/opportunities', id],
  Contract: (id) => ['/contracts', id],
  WorkOrder: (id) => ['/maintenance/work-orders', id],
  MaintenanceSchedule: (_id) => ['/maintenance/schedules'],
};

// Scope prefixes map module keyword to types
const SCOPE_MAP: Record<string, SearchResultType[]> = {
  hr: ['Employee'],
  crm: ['Lead', 'Contact', 'Opportunity'],
  contracts: ['Contract'],
  maintenance: ['WorkOrder', 'MaintenanceSchedule'],
};

const SCOPE_LABELS: Record<string, string> = {
  hr: 'HR',
  crm: 'CRM',
  contracts: 'Contracts',
  maintenance: 'Maintenance',
};

function loadRecent(): RecentItem[] {
  try {
    const raw = localStorage.getItem(RECENT_STORAGE_KEY);
    return raw ? (JSON.parse(raw) as RecentItem[]) : [];
  } catch {
    return [];
  }
}

function saveRecent(items: RecentItem[]): void {
  try {
    localStorage.setItem(RECENT_STORAGE_KEY, JSON.stringify(items));
  } catch { /* storage unavailable */ }
}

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
  readonly quickActions = QUICK_ACTIONS;

  query = '';
  open = signal(false);
  loading = signal(false);
  results = signal<SearchResult[]>([]);
  activeIndex = signal(0);
  focusRequested = signal(0);
  recentItems = signal<RecentItem[]>(loadRecent());

  // Parse scope prefix from query (e.g. "crm:john" → "crm")
  readonly scopePrefix = computed(() => {
    const match = /^([a-z]+):/.exec(this.query);
    return match && SCOPE_MAP[match[1]] ? match[1] : null;
  });

  readonly scopeLabel = computed(() => {
    const p = this.scopePrefix();
    return p ? SCOPE_LABELS[p] : null;
  });

  // Query after stripping scope prefix
  readonly effectiveQuery = computed(() => {
    const prefix = this.scopePrefix();
    return prefix ? this.query.slice(prefix.length + 1).trim() : this.query.trim();
  });

  // Results filtered by scope (if any)
  readonly filteredResults = computed(() => {
    const prefix = this.scopePrefix();
    if (!prefix) return this.results();
    const allowed = SCOPE_MAP[prefix];
    return this.results().filter((r) => allowed.includes(r.type));
  });

  // Results grouped by module label, each group carrying its flat start index
  readonly groupedFlatResults = computed(() => {
    const groups = new Map<string, SearchResult[]>();
    for (const r of this.filteredResults()) {
      const label = TYPE_LABELS[r.type];
      if (!groups.has(label)) groups.set(label, []);
      groups.get(label)!.push(r);
    }
    let idx = 0;
    return [...groups.entries()].map(([label, items]) => {
      const startIndex = idx;
      idx += items.length;
      return { label, startIndex, items };
    });
  });

  // Flat list for keyboard navigation — recent+quick when idle, results when searching
  readonly flatItems = computed((): Array<
    | { kind: 'result'; result: SearchResult }
    | { kind: 'recent'; item: RecentItem }
    | { kind: 'quick'; action: QuickAction }
  > => {
    if (this.effectiveQuery().length >= MIN_QUERY_LENGTH) {
      return this.filteredResults().map((r) => ({ kind: 'result' as const, result: r }));
    }
    return [
      ...this.recentItems().map((item) => ({ kind: 'recent' as const, item })),
      ...QUICK_ACTIONS.map((action) => ({ kind: 'quick' as const, action })),
    ];
  });

  readonly showIdle = computed(() => this.effectiveQuery().length < MIN_QUERY_LENGTH);

  // Flat index helpers for template
  flatIndexOfQuick(i: number): number {
    return this.recentItems().length + i;
  }

  openPalette(): void {
    this.open.set(true);
    this.focusRequested.update((n) => n + 1);
  }

  onQueryChange(): void {
    this.activeIndex.set(0);
    if (this.debounceHandle) clearTimeout(this.debounceHandle);

    const term = this.effectiveQuery();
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
      // Discard stale responses if query changed while request was in flight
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
    const items = this.flatItems();
    if (event.key === 'Escape') {
      event.preventDefault();
      this.close();
    } else if (event.key === 'ArrowDown') {
      event.preventDefault();
      if (items.length > 0) this.activeIndex.set((this.activeIndex() + 1) % items.length);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      if (items.length > 0) this.activeIndex.set((this.activeIndex() - 1 + items.length) % items.length);
    } else if (event.key === 'Enter') {
      event.preventDefault();
      const active = items[this.activeIndex()];
      if (active) this.selectFlatItem(active);
    }
  }

  iconFor(type: SearchResultType): IconName {
    return TYPE_ICONS[type];
  }

  select(result: SearchResult): void {
    this.addRecent({
      label: result.title,
      subtitle: `${TYPE_LABELS[result.type]} · ${result.subtitle}`,
      route: TYPE_ROUTES[result.type](result.id),
      icon: TYPE_ICONS[result.type],
      ts: Date.now(),
    });
    this.close();
    this.router.navigate(TYPE_ROUTES[result.type](result.id));
  }

  selectFlatItem(item: ReturnType<typeof this.flatItems>[number]): void {
    if (item.kind === 'result') {
      this.select(item.result);
    } else if (item.kind === 'recent') {
      this.close();
      this.router.navigate(item.item.route);
    } else {
      this.close();
      this.router.navigate(item.action.route);
    }
  }

  private addRecent(item: RecentItem): void {
    const routeKey = item.route.join('/');
    const current = this.recentItems().filter((r) => r.route.join('/') !== routeKey);
    const next = [item, ...current].slice(0, MAX_RECENT);
    this.recentItems.set(next);
    saveRecent(next);
  }

  close(): void {
    this.open.set(false);
    this.query = '';
    this.results.set([]);
    this.activeIndex.set(0);
  }
}
