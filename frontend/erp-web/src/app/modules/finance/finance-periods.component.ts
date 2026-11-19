import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FinanceService, FinancialPeriodDto } from './finance.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import type { BadgeTone } from '../../shared/components/badge.component';

@Component({
  selector: 'app-finance-periods',
  standalone: true,
  imports: [DatePipe, PageHeaderComponent, ButtonComponent, BadgeComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './finance-periods.component.html',
})
export class FinancePeriodsComponent implements OnInit {
  private readonly svc = inject(FinanceService);

  periods = signal<FinancialPeriodDto[]>([]);
  loading = signal(true);
  actingKey = signal<string | null>(null);
  error = signal<string | null>(null);

  openCount = computed(() => this.periods().filter(p => !p.isClosed).length);
  closedCount = computed(() => this.periods().filter(p => p.isClosed).length);

  readonly monthNames = ['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec'];

  async ngOnInit() {
    await this.load();
    this.loading.set(false);
  }

  private async load() {
    this.periods.set(await this.svc.getFinancialPeriods());
  }

  async closePeriod(p: FinancialPeriodDto) {
    const key = `${p.year}-${p.month}`;
    this.actingKey.set(key);
    this.error.set(null);
    try {
      await this.svc.closeFinancialPeriod(p.year, p.month);
      await this.load();
    } catch { this.error.set('Failed to close period.'); }
    finally { this.actingKey.set(null); }
  }

  async reopenPeriod(p: FinancialPeriodDto) {
    const key = `${p.year}-${p.month}`;
    this.actingKey.set(key);
    this.error.set(null);
    try {
      await this.svc.reopenFinancialPeriod(p.year, p.month);
      await this.load();
    } catch { this.error.set('Failed to reopen period.'); }
    finally { this.actingKey.set(null); }
  }

  periodKey(p: FinancialPeriodDto) { return `${p.year}-${p.month}`; }
  monthLabel(m: number) { return this.monthNames[m - 1] ?? String(m); }
  tone(p: FinancialPeriodDto): BadgeTone { return p.isClosed ? 'neutral' : 'success'; }
}
