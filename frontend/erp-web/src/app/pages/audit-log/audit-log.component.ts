import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuditLogEntry, AuditLogService } from '../../core/audit/audit-log.service';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';

const PAGE_SIZE = 10;

type DatePreset = 'today' | '7d' | '30d' | 'custom';

function toIsoDate(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-audit-log',
  standalone: true,
  imports: [
    DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './audit-log.component.html',
})
export class AuditLogComponent implements OnInit {
  private readonly auditSvc = inject(AuditLogService);

  readonly breadcrumbs = [
    { label: 'Organisation', routerLink: '/organisation' },
    { label: 'Audit Log' },
  ];

  readonly pageSize = PAGE_SIZE;

  loading = signal(true);
  exporting = signal(false);
  entries = signal<AuditLogEntry[]>([]);
  total = signal(0);
  currentPage = signal(1);
  distinctActions = signal<string[]>([]);

  // Filter state — each change resets to page 1 and re-fetches
  actionFilter = signal('');
  fromDate = signal('');
  toDate = signal('');
  datePreset = signal<DatePreset>('30d');

  readonly presets: { value: DatePreset; label: string }[] = [
    { value: 'today', label: 'Today' },
    { value: '7d', label: 'Last 7 days' },
    { value: '30d', label: 'Last 30 days' },
    { value: 'custom', label: 'Custom range' },
  ];

  // Client-side text search on the loaded page
  searchQuery = signal('');

  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.total() / PAGE_SIZE)));

  readonly filtered = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    if (!q) return this.entries();
    return this.entries().filter(
      (e) =>
        e.actorName.toLowerCase().includes(q) ||
        e.details.toLowerCase().includes(q) ||
        e.action.toLowerCase().includes(q),
    );
  });

  readonly rangeStart = computed(() => (this.currentPage() - 1) * PAGE_SIZE + 1);
  readonly rangeEnd = computed(() => Math.min(this.currentPage() * PAGE_SIZE, this.total()));
  readonly hasActiveFilters = computed(() => !!this.actionFilter() || this.datePreset() !== '30d');

  actionTone(action: string): BadgeTone {
    if (/delete|reject|cancel|offboard|suspend/i.test(action)) return 'danger';
    if (/create|invite|approve|activate|enable/i.test(action)) return 'success';
    if (/update|change|edit|grant|revoke/i.test(action)) return 'warning';
    return 'neutral';
  }

  selectPreset(preset: DatePreset): void {
    this.datePreset.set(preset);
    const today = new Date();
    if (preset === 'today') {
      const d = toIsoDate(today);
      this.fromDate.set(d);
      this.toDate.set(d);
    } else if (preset === '7d') {
      const from = new Date(today); from.setDate(from.getDate() - 6);
      this.fromDate.set(toIsoDate(from));
      this.toDate.set(toIsoDate(today));
    } else if (preset === '30d') {
      const from = new Date(today); from.setDate(from.getDate() - 29);
      this.fromDate.set(toIsoDate(from));
      this.toDate.set(toIsoDate(today));
    } else {
      // custom — keep current dates, just allow editing
    }
  }

  onCustomDateChange(): void {
    this.datePreset.set('custom');
  }

  async applyFilters(): Promise<void> {
    this.currentPage.set(1);
    await this.fetch();
  }

  async exportCsv(): Promise<void> {
    this.exporting.set(true);
    try {
      await this.auditSvc.downloadCsv({
        from: this.fromDate() || undefined,
        to: this.toDate() || undefined,
        action: this.actionFilter() || undefined,
      });
    } finally {
      this.exporting.set(false);
    }
  }

  async clearFilters(): Promise<void> {
    this.actionFilter.set('');
    this.fromDate.set('');
    this.toDate.set('');
    this.searchQuery.set('');
    this.datePreset.set('30d');
    this.currentPage.set(1);
    await this.fetch();
  }

  async goToPage(page: number): Promise<void> {
    if (page < 1 || page > this.totalPages()) return;
    this.currentPage.set(page);
    await this.fetch();
  }

  readonly pageNumbers = computed(() => {
    const total = this.totalPages();
    const current = this.currentPage();
    if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1);
    const pages: (number | null)[] = [];
    pages.push(1);
    if (current > 3) pages.push(null);
    for (let p = Math.max(2, current - 1); p <= Math.min(total - 1, current + 1); p++) pages.push(p);
    if (current < total - 2) pages.push(null);
    pages.push(total);
    return pages;
  });

  private async fetch(): Promise<void> {
    this.loading.set(true);
    try {
      const params = {
        take: PAGE_SIZE,
        skip: (this.currentPage() - 1) * PAGE_SIZE,
        from: this.fromDate() || undefined,
        to: this.toDate() || undefined,
        action: this.actionFilter() || undefined,
      };
      const [entries, total] = await Promise.all([
        this.auditSvc.getAll(params),
        this.auditSvc.getCount({ from: params.from, to: params.to, action: params.action }),
      ]);
      this.entries.set(entries);
      this.total.set(total);
    } catch {
      // silent
    } finally {
      this.loading.set(false);
    }
  }

  async ngOnInit(): Promise<void> {
    // Apply the default 30-day preset before first fetch
    this.selectPreset('30d');
    try {
      const [, actions] = await Promise.all([
        this.fetch(),
        this.auditSvc.getDistinctActions(),
      ]);
      this.distinctActions.set(actions);
    } catch {
      this.loading.set(false);
    }
  }
}
