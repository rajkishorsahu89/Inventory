import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { PosDashboardDto, PosService } from './pos.service';

function formatInr(n: number): string {
  if (n >= 10_000_000) return `₹${(n / 10_000_000).toFixed(2)}Cr`;
  if (n >= 100_000)    return `₹${(n / 100_000).toFixed(1)}L`;
  if (n >= 1_000)      return `₹${(n / 1_000).toFixed(1)}K`;
  return `₹${n.toFixed(0)}`;
}

@Component({
  selector: 'app-pos-dashboard',
  standalone: true,
  imports: [ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './pos-dashboard.component.html',
})
export class PosDashboardComponent implements OnInit {
  private readonly posService = inject(PosService);
  readonly router = inject(Router);

  loading = signal(true);
  dashboard = signal<PosDashboardDto | null>(null);

  /** Fill in all 7 days (6 days ago → today) even if no sales on some. */
  readonly last7DaysBars = computed(() => {
    const d = this.dashboard();
    if (!d) return [];
    const byDate = new Map(d.last7Days.map(b => [b.date, b]));
    return Array.from({ length: 7 }, (_, i) => {
      const dt = new Date();
      dt.setDate(dt.getDate() - 6 + i);
      const iso = dt.toISOString().slice(0, 10);
      const bar = byDate.get(iso) ?? { date: iso, count: 0, revenue: 0 };
      return { ...bar, isToday: i === 6 };
    });
  });

  readonly last7DaysTotal = computed(() => this.last7DaysBars().reduce((s, b) => s + b.revenue, 0));
  readonly last7DaysCount = computed(() => this.last7DaysBars().reduce((s, b) => s + b.count, 0));

  readonly maxLast7Revenue = computed(() => {
    const m = Math.max(...this.last7DaysBars().map(b => b.revenue));
    return m > 0 ? m : 1;
  });

  readonly maxTodayPayRevenue = computed(() => {
    const rows = this.dashboard()?.todayByPayment ?? [];
    const m = Math.max(...rows.map(r => r.revenue));
    return m > 0 ? m : 1;
  });

  async ngOnInit(): Promise<void> {
    try {
      this.dashboard.set(await this.posService.getDashboard());
    } finally {
      this.loading.set(false);
    }
  }

  barPx(value: number, max: number, containerPx = 96): number {
    return max > 0 ? Math.max(3, Math.round((value / max) * containerPx)) : 3;
  }

  barPct(value: number, max: number): number {
    return max > 0 ? Math.max(2, (value / max) * 100) : 2;
  }

  formatPct(value: number, max: number): string {
    return max > 0 ? `${Math.round((value / max) * 100)}%` : '0%';
  }

  formatInr = formatInr;

  formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('en-IN', { month: 'short', day: 'numeric' });
  }

  formatDateShort(iso: string): string {
    return new Date(iso).toLocaleDateString('en-IN', { weekday: 'short' });
  }

  formatTime(iso: string): string {
    return new Date(iso).toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit', hour12: true });
  }
}
