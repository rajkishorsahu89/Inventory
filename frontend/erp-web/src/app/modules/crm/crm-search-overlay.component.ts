import { Component, OnInit, computed, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { Contact, ContactService } from './contacts/contact.service';
import { Lead, LeadService } from './leads/lead.service';
import { Opportunity, OpportunityService } from './opportunities/opportunity.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

interface SearchResult {
  id: string;
  title: string;
  subtitle: string;
  type: 'contact' | 'lead' | 'opportunity';
  link: string[];
}

@Component({
  selector: 'app-crm-search-overlay',
  standalone: true,
  imports: [FormsModule, IconComponent],
  template: `
    <div
      class="fixed inset-0 z-50 flex items-start justify-center bg-bg/80 pt-[10vh] backdrop-blur-sm"
      (click)="close.emit()"
    >
      <div
        class="mx-4 w-full max-w-2xl overflow-hidden rounded-2xl border border-border bg-surface shadow-[var(--shadow-lg)]"
        (click)="$event.stopPropagation()"
      >
        <!-- Search input -->
        <div class="flex items-center gap-3 border-b border-border px-4 py-3.5">
          <app-icon name="search" [size]="5" class="shrink-0 text-fg-muted" />
          <input
            autofocus
            type="text"
            [ngModel]="query()"
            (ngModelChange)="query.set($event)"
            name="crmQuery"
            placeholder="Search contacts, leads, opportunities…"
            class="flex-1 bg-transparent text-[13px] text-fg placeholder:text-fg-subtle outline-none"
            (keydown.escape)="close.emit()"
          />
          @if (query().length > 0) {
            <button type="button" (click)="query.set('')" class="text-fg-muted hover:text-fg">
              <app-icon name="x" [size]="4" />
            </button>
          }
        </div>

        <!-- Results -->
        <div class="max-h-[60vh] overflow-y-auto">
          @if (loading()) {
            <div class="flex items-center justify-center py-12 text-[13px] text-fg-muted">Loading…</div>
          } @else if (query().trim().length < 2) {
            <div class="px-4 py-10 text-center text-[13px] text-fg-muted">Type at least 2 characters to search</div>
          } @else if (results().length === 0) {
            <div class="px-4 py-10 text-center text-[13px] text-fg-muted">No results for "{{ query() }}"</div>
          } @else {
            @for (group of groupedResults(); track group.type) {
              <div class="border-b border-border/50 last:border-b-0">
                <p class="px-4 py-2 text-[10px] font-bold uppercase tracking-widest text-fg-subtle">{{ group.label }}</p>
                @for (result of group.items; track result.id) {
                  <button
                    type="button"
                    class="flex w-full items-center gap-3 px-4 py-3 text-left transition-colors hover:bg-surface-hover"
                    (click)="navigate(result)"
                  >
                    <span [class]="'flex size-8 shrink-0 items-center justify-center rounded-lg ' + typeIconClass(result.type)">
                      <app-icon [name]="typeIcon(result.type)" [size]="4" />
                    </span>
                    <span class="min-w-0 flex-1">
                      <span class="block truncate text-[13px] font-medium text-fg">{{ result.title }}</span>
                      <span class="block truncate text-[11px] text-fg-muted">{{ result.subtitle }}</span>
                    </span>
                    <app-icon name="chevron-right" [size]="4" class="shrink-0 text-fg-subtle" />
                  </button>
                }
              </div>
            }
          }
        </div>

        <!-- Footer -->
        <div class="flex items-center justify-between border-t border-border px-4 py-2.5 text-[11px] text-fg-subtle">
          <span>{{ results().length }} result{{ results().length !== 1 ? 's' : '' }}</span>
          <span>Esc to close</span>
        </div>
      </div>
    </div>
  `,
})
export class CrmSearchOverlayComponent implements OnInit {
  private readonly router = inject(Router);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly leadService = inject(LeadService);
  private readonly contactService = inject(ContactService);
  private readonly opportunityService = inject(OpportunityService);

  readonly close = output<void>();

  loading = signal(true);
  query = signal('');

  private leads = signal<Lead[]>([]);
  private contacts = signal<Contact[]>([]);
  private opportunities = signal<Opportunity[]>([]);

  readonly results = computed<SearchResult[]>(() => {
    const q = this.query().trim().toLowerCase();
    if (q.length < 2) return [];

    const contactResults: SearchResult[] = this.contacts()
      .filter((c) => `${c.firstName} ${c.lastName} ${c.email} ${c.companyName}`.toLowerCase().includes(q))
      .slice(0, 5)
      .map((c) => ({
        id: c.id,
        title: `${c.firstName} ${c.lastName}`,
        subtitle: `${c.companyName} · ${c.email}`,
        type: 'contact' as const,
        link: ['/crm/contacts', c.id],
      }));

    const leadResults: SearchResult[] = this.leads()
      .filter((l) => `${l.firstName} ${l.lastName} ${l.email} ${l.company}`.toLowerCase().includes(q))
      .slice(0, 5)
      .map((l) => ({
        id: l.id,
        title: `${l.firstName} ${l.lastName}`,
        subtitle: `${l.company} · ${l.status}`,
        type: 'lead' as const,
        link: ['/crm/leads', l.id],
      }));

    const oppResults: SearchResult[] = this.opportunities()
      .filter((o) => o.title.toLowerCase().includes(q))
      .slice(0, 5)
      .map((o) => ({
        id: o.id,
        title: o.title,
        subtitle: `${o.stage} · ${this.orgCurrency.symbol()}${o.estimatedValue.toLocaleString('en-IN')}`,
        type: 'opportunity' as const,
        link: ['/crm/opportunities', o.id],
      }));

    return [...contactResults, ...leadResults, ...oppResults];
  });

  readonly groupedResults = computed(() => {
    const all = this.results();
    return [
      { type: 'contact', label: 'Contacts', items: all.filter((r) => r.type === 'contact') },
      { type: 'lead', label: 'Leads', items: all.filter((r) => r.type === 'lead') },
      { type: 'opportunity', label: 'Opportunities', items: all.filter((r) => r.type === 'opportunity') },
    ].filter((g) => g.items.length > 0);
  });

  async ngOnInit(): Promise<void> {
    try {
      const [leads, contacts, opportunities] = await Promise.all([
        this.leadService.getAll(),
        this.contactService.getAll(),
        this.opportunityService.getAll(),
      ]);
      this.leads.set(leads);
      this.contacts.set(contacts);
      this.opportunities.set(opportunities);
    } finally {
      this.loading.set(false);
    }
  }

  navigate(result: SearchResult): void {
    this.router.navigate(result.link);
    this.close.emit();
  }

  typeIcon(type: string): IconName {
    switch (type) {
      case 'contact': return 'user-circle';
      case 'lead': return 'clipboard-list';
      default: return 'banknote';
    }
  }

  typeIconClass(type: string): string {
    switch (type) {
      case 'contact': return 'bg-emerald-500/10 text-emerald-700 dark:text-emerald-400';
      case 'lead': return 'bg-primary/10 text-primary';
      default: return 'bg-amber-500/10 text-amber-600 dark:text-amber-400';
    }
  }
}
