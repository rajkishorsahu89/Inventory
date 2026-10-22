import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { GratuityEstimateSummary, GratuityService } from './gratuity.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const PAGE_SIZE = 20;

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-gratuity-liability',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, StatCardComponent, TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './gratuity-liability.component.html',
})
export class GratuityLiabilityComponent implements OnInit {
  private readonly gratuityService = inject(GratuityService);

  readonly breadcrumbs = [{ label: 'Gratuity liability' }];

  estimates = signal<GratuityEstimateSummary[]>([]);
  loading = signal(true);
  asOfDate = todayIso();

  search = signal('');

  totalLiability = computed(() => this.estimates().reduce((sum, e) => sum + (e.eligible ? e.amount : 0), 0));
  eligibleCount = computed(() => this.estimates().filter((e) => e.eligible).length);

  filteredEstimates = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.estimates();
    return this.estimates().filter((e) => e.employeeName.toLowerCase().includes(term));
  });

  sort = signal<SortState | null>({ key: 'amount', direction: 'desc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  sortedEstimates = computed(() => {
    const state = this.sort();
    const list = [...this.filteredEstimates()];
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

  pagedEstimates = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedEstimates().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredEstimates();
      this.page.set(1);
    });
  }

  private sortValue(estimate: GratuityEstimateSummary, key: string): string | number {
    switch (key) {
      case 'employee':
        return estimate.employeeName.toLowerCase();
      case 'joined':
        return estimate.dateOfJoining;
      case 'years':
        return estimate.completedYears;
      case 'basic':
        return estimate.lastDrawnBasic;
      case 'amount':
        return estimate.amount;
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
      this.estimates.set(await this.gratuityService.getAllEstimates(this.asOfDate));
    } finally {
      this.loading.set(false);
    }
  }
}
