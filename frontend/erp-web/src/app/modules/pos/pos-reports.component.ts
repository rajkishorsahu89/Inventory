import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { PosReportsDto, PosService } from './pos.service';

const PERIOD_OPTIONS = [
  { days: 7,   label: '7 days' },
  { days: 30,  label: '30 days' },
  { days: 90,  label: '90 days' },
  { days: 365, label: '12 months' },
];

function formatInr(n: number): string {
  if (n >= 10_000_000) return `₹${(n / 10_000_000).toFixed(2)}Cr`;
  if (n >= 100_000)    return `₹${(n / 100_000).toFixed(1)}L`;
  if (n >= 1_000)      return `₹${(n / 1_000).toFixed(1)}K`;
  return `₹${n.toFixed(0)}`;
}

function fmtHour(h: number): string {
  if (h === 0) return '12am';
  if (h < 12)  return `${h}am`;
  if (h === 12) return '12pm';
  return `${h - 12}pm`;
}

@Component({
  selector: 'app-pos-reports',
  standalone: true,
  imports: [
    DecimalPipe,
    ButtonComponent, CardComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './pos-reports.component.html',
})
export class PosReportsComponent implements OnInit {
  private readonly posService = inject(PosService);

  readonly periodOptions = PERIOD_OPTIONS;
  selectedDays = signal(30);
  showCustom = signal(false);
  customFrom = signal('');
  customTo = signal('');
  loading = signal(true);
  data = signal<PosReportsDto | null>(null);

  readonly maxDailyRevenue = computed(() => {
    const rows = this.data()?.dailySales ?? [];
    return rows.length > 0 ? Math.max(...rows.map(r => r.revenue)) : 1;
  });

  readonly maxPaymentRevenue = computed(() => {
    const rows = this.data()?.paymentBreakdown ?? [];
    return rows.length > 0 ? Math.max(...rows.map(r => r.revenue)) : 1;
  });

  readonly hourlyBars = computed(() => {
    const byHour = new Map(this.data()?.salesByHour.map(h => [h.hour, h]) ?? []);
    return Array.from({ length: 24 }, (_, i) => byHour.get(i) ?? { hour: i, count: 0, revenue: 0 });
  });

  readonly maxHourlyCount = computed(() => {
    const bars = this.hourlyBars();
    const m = Math.max(...bars.map(b => b.count));
    return m > 0 ? m : 1;
  });

  readonly dowBars = computed(() => {
    const days = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
    const byDay = new Map(this.data()?.salesByDayOfWeek.map(d => [d.day, d]) ?? []);
    return days.map(d => byDay.get(d) ?? { day: d, count: 0, revenue: 0 });
  });

  readonly maxDowCount = computed(() => {
    const bars = this.dowBars();
    const m = Math.max(...bars.map(b => b.count));
    return m > 0 ? m : 1;
  });

  async ngOnInit(): Promise<void> { await this.load(); }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      const cf = this.customFrom(), ct = this.customTo();
      const params = (this.showCustom() && cf && ct)
        ? { from: cf, to: ct }
        : { days: this.selectedDays() };
      this.data.set(await this.posService.getReports(params));
    } finally {
      this.loading.set(false);
    }
  }

  async selectPeriod(days: number): Promise<void> {
    this.showCustom.set(false);
    this.selectedDays.set(days);
    await this.load();
  }

  toggleCustom(): void { this.showCustom.update(v => !v); }
  setCustomFrom(e: Event): void { this.customFrom.set((e.target as HTMLInputElement).value); }
  setCustomTo(e: Event): void { this.customTo.set((e.target as HTMLInputElement).value); }
  async applyCustom(): Promise<void> {
    if (this.customFrom() && this.customTo()) await this.load();
  }

  barPx(value: number, max: number, containerPx = 128): number {
    return max > 0 ? Math.max(3, Math.round((value / max) * containerPx)) : 3;
  }

  barPct(value: number, max: number): number {
    return max > 0 ? Math.max(2, (value / max) * 100) : 2;
  }

  peakHourLabel(): string {
    const h = this.data()?.peakHour ?? -1;
    if (h < 0) return '—';
    return `${fmtHour(h)} – ${fmtHour(h + 1)}`;
  }

  growthPositive(): boolean { return (this.data()?.revenueGrowthPct ?? 0) >= 0; }
  growthLabel(): string {
    const g = this.data()?.revenueGrowthPct ?? 0;
    return `${g >= 0 ? '+' : ''}${g}%`;
  }

  periodLabel(): string {
    if (this.showCustom() && this.customFrom() && this.customTo()) return 'custom range';
    return `${this.selectedDays()} days`;
  }

  formatInr = formatInr;
  fmtHour = fmtHour;

  formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('en-IN', { month: 'short', day: 'numeric' });
  }
}
