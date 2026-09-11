import { DatePipe } from '@angular/common';
import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminService, OrganisationSummary } from '../../core/admin/admin.service';

const PAGE_SIZE = 20;
const SEARCH_DEBOUNCE_MS = 300;

@Component({
  selector: 'app-organisations',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink],
  templateUrl: './organisations.component.html',
})
export class OrganisationsComponent implements OnInit, OnDestroy {
  private readonly adminService = inject(AdminService);
  private searchDebounceHandle: ReturnType<typeof setTimeout> | undefined;

  loading = signal(true);
  organisations = signal<OrganisationSummary[]>([]);
  totalCount = signal(0);
  page = signal(1);
  searchTerm = '';

  readonly pageSize = PAGE_SIZE;
  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize)));

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  ngOnDestroy(): void {
    clearTimeout(this.searchDebounceHandle);
  }

  onSearchChange(): void {
    clearTimeout(this.searchDebounceHandle);
    this.searchDebounceHandle = setTimeout(() => {
      this.page.set(1);
      this.refresh();
    }, SEARCH_DEBOUNCE_MS);
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.totalPages()) return;
    this.page.set(page);
    this.refresh();
  }

  private async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const result = await this.adminService.listOrganisations(this.searchTerm, this.page(), this.pageSize);
      this.organisations.set(result.items);
      this.totalCount.set(result.totalCount);
    } finally {
      this.loading.set(false);
    }
  }
}
