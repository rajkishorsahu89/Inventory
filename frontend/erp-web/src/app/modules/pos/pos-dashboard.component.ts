import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { PosDashboardDto, PosService } from './pos.service';

@Component({
  selector: 'app-pos-dashboard',
  standalone: true,
  imports: [ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './pos-dashboard.component.html',
})
export class PosDashboardComponent implements OnInit {
  private readonly posService = inject(PosService);
  readonly router = inject(Router);
  readonly orgCurrency = inject(OrgCurrencyService);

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

  readonly maxLast7Count = computed(() => {
    const m = Math.max(...this.last7DaysBars().map(b => b.count));
    return m > 0 ? m : 1;
  });

  readonly maxTodayPayRevenue = computed(() => {
    const rows = this.dashboard()?.todayByPayment ?? [];
    const m = Math.max(...rows.map(r => r.revenue));
    return m > 0 ? m : 1;
  });

  // 7-day chart toggle
  chartView = signal<'revenue' | 'transactions'>('revenue');

  // Peak hours: only show business hours 6am–11pm (indices 6–23), trim leading/trailing zeros
  readonly peakHourBars = computed(() => {
    const hours = this.dashboard()?.hourlySalesToday ?? [];
    return hours.slice(6, 23); // 6am to 10pm
  });
  readonly maxHourlyCount = computed(() => {
    const m = Math.max(...this.peakHourBars().map(h => h.count));
    return m > 0 ? m : 1;
  });
  readonly peakHour = computed(() => {
    const bars = this.peakHourBars();
    if (bars.every(b => b.count === 0)) return null;
    return bars.reduce((best, h) => h.count > best.count ? h : best);
  });

  // Top products today
  readonly topProducts = computed(() => this.dashboard()?.topProductsToday ?? []);
  readonly maxTopProductQty = computed(() => {
    const m = Math.max(...this.topProducts().map(p => p.qty));
    return m > 0 ? m : 1;
  });

  // Sparkline: last 7 days revenue as SVG points (60×24 viewBox)
  readonly sparklinePath = computed(() => {
    const bars = this.last7DaysBars();
    if (bars.length === 0) return '';
    const max = Math.max(...bars.map(b => b.revenue));
    if (max === 0) return '';
    const pts = bars.map((b, i) => {
      const x = (i / (bars.length - 1)) * 58 + 1;
      const y = 23 - (b.revenue / max) * 20;
      return `${x.toFixed(1)},${y.toFixed(1)}`;
    });
    return `M${pts.join('L')}`;
  });

  formatHour(h: number): string {
    if (h === 0) return '12a';
    if (h < 12) return `${h}a`;
    if (h === 12) return '12p';
    return `${h - 12}p`;
  }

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
