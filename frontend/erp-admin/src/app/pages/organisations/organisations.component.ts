import { DatePipe } from '@angular/common';
import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminService, OrganisationSummary } from '../../core/admin/admin.service';
import { ButtonComponent } from '../../shared/button.component';

const PAGE_SIZE = 20;
const SEARCH_DEBOUNCE_MS = 300;

const AVATAR_PALETTES = [
  { bg: '#e0e7ff', fg: '#4338ca' },
  { bg: '#dbeafe', fg: '#1d4ed8' },
  { bg: '#d1fae5', fg: '#065f46' },
  { bg: '#fce7f3', fg: '#9d174d' },
  { bg: '#fef3c7', fg: '#92400e' },
  { bg: '#ede9fe', fg: '#5b21b6' },
  { bg: '#ffedd5', fg: '#9a3412' },
  { bg: '#e0f2fe', fg: '#0369a1' },
];

const STATUS_CLASSES: Record<string, string> = {
  Active:    'bg-emerald-500/10 text-emerald-700 dark:text-emerald-400',
  Trial:     'bg-blue-500/10 text-blue-700 dark:text-blue-400',
  PastDue:   'bg-amber-500/10 text-amber-700 dark:text-amber-400',
  Expired:   'bg-red-500/10 text-red-700 dark:text-red-400',
  Cancelled: 'bg-red-500/10 text-red-700 dark:text-red-400',
  Suspended: 'bg-amber-500/10 text-amber-700 dark:text-amber-400',
};

@Component({
  selector: 'app-organisations',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, ButtonComponent],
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

  avatarBg(name: string): string {
    return AVATAR_PALETTES[this.hashCode(name) % AVATAR_PALETTES.length].bg;
  }

  avatarFg(name: string): string {
    return AVATAR_PALETTES[this.hashCode(name) % AVATAR_PALETTES.length].fg;
  }

  subStatusClass(status: string | null): string {
    return STATUS_CLASSES[status ?? ''] ?? 'bg-surface-hover text-fg-muted';
  }

  private hashCode(s: string): number {
    let h = 0;
    for (let i = 0; i < s.length; i++) h = (Math.imul(31, h) + s.charCodeAt(i)) | 0;
    return Math.abs(h);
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
