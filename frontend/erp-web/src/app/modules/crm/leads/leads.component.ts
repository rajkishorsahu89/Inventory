import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Lead, LeadService } from './lead.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  New: 'neutral',
  Contacted: 'primary',
  Qualified: 'success',
  Unqualified: 'danger',
  Converted: 'warning',
};

const PAGE_SIZE = 20;

@Component({
  selector: 'app-leads',
  standalone: true,
  imports: [
    FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, TableToolbarComponent,
  ],
  templateUrl: './leads.component.html',
})
export class LeadsComponent implements OnInit {
  private readonly leadService = inject(LeadService);
  private readonly toast = inject(ToastService);

  leads = signal<Lead[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);

  search = signal('');
  sort = signal<SortState | null>({ key: 'name', direction: 'asc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  filteredLeads = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.leads();
    return this.leads().filter((l) => {
      const haystack = `${l.firstName} ${l.lastName} ${l.company} ${l.email} ${l.source}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sortedLeads = computed(() => {
    const state = this.sort();
    const list = [...this.filteredLeads()];
    if (!state) return list;

    const direction = state.direction === 'asc' ? 1 : -1;
    return list.sort((a, b) => {
      const left = this.sortValue(a, state.key);
      const right = this.sortValue(b, state.key);
      if (left < right) return -1 * direction;
      if (left > right) return 1 * direction;
      return 0;
    });
  });

  pagedLeads = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedLeads().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredLeads();
      this.page.set(1);
    });
  }

  private sortValue(lead: Lead, key: string): string | number {
    switch (key) {
      case 'name':
        return `${lead.firstName} ${lead.lastName}`.toLowerCase();
      case 'company':
        return lead.company.toLowerCase();
      case 'email':
        return lead.email.toLowerCase();
      case 'source':
        return lead.source.toLowerCase();
      case 'status':
        return lead.status;
      default:
        return '';
    }
  }

  onSort(state: SortState): void {
    this.sort.set(state);
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.leads.set(await this.leadService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  async qualify(lead: Lead): Promise<void> {
    this.actingId.set(lead.id);
    try {
      await this.leadService.qualify(lead.id);
      this.toast.success(`${lead.firstName} ${lead.lastName} marked as qualified.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not qualify this lead.');
    } finally {
      this.actingId.set(null);
    }
  }

  async disqualify(lead: Lead): Promise<void> {
    this.actingId.set(lead.id);
    try {
      await this.leadService.disqualify(lead.id);
      this.toast.info(`${lead.firstName} ${lead.lastName} marked as unqualified.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not disqualify this lead.');
    } finally {
      this.actingId.set(null);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
