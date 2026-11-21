import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { FinanceService, FinancialPeriodDto } from './finance.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { ModalComponent } from '../../shared/components/modal.component';
import type { BadgeTone } from '../../shared/components/badge.component';

@Component({
  selector: 'app-finance-periods',
  standalone: true,
  imports: [DatePipe, FormsModule, PageHeaderComponent, ButtonComponent, BadgeComponent, SkeletonComponent, StatCardComponent, SelectComponent, ModalComponent],
  templateUrl: './finance-periods.component.html',
})
export class FinancePeriodsComponent implements OnInit {
  private readonly svc = inject(FinanceService);

  periods = signal<FinancialPeriodDto[]>([]);
  loading = signal(true);
  actingKey = signal<string | null>(null);
  generating = signal(false);
  error = signal<string | null>(null);
  confirmClose = signal<FinancialPeriodDto | null>(null);
  confirmReopen = signal<FinancialPeriodDto | null>(null);

  readonly currentYear = new Date().getFullYear();
  generateYear = signal(this.currentYear);
  generateYearStr = String(this.currentYear);

  readonly yearOptions: SelectOption[] = Array.from({ length: 5 }, (_, i) => {
    const y = this.currentYear - 1 + i;
    return { value: String(y), label: String(y) };
  });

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

  async generatePeriods() {
    this.generating.set(true);
    this.error.set(null);
    try {
      await this.svc.generatePeriods(this.generateYear());
      await this.load();
    } catch { this.error.set('Failed to generate periods.'); }
    finally { this.generating.set(false); }
  }

  closePeriod(p: FinancialPeriodDto) { this.confirmClose.set(p); }
  reopenPeriod(p: FinancialPeriodDto) { this.confirmReopen.set(p); }

  async doClose() {
    const p = this.confirmClose();
    if (!p) return;
    this.confirmClose.set(null);
    const key = `${p.year}-${p.month}`;
    this.actingKey.set(key);
    this.error.set(null);
    try {
      await this.svc.closeFinancialPeriod(p.year, p.month);
      await this.load();
    } catch { this.error.set('Failed to close period.'); }
    finally { this.actingKey.set(null); }
  }

  async doReopen() {
    const p = this.confirmReopen();
    if (!p) return;
    this.confirmReopen.set(null);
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
