import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { Employee } from '../hr/employees/employee.service';
import { EssService, Payslip, PayslipSummary } from './ess.service';

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

interface PayslipYearGroup {
  year: number;
  items: PayslipSummary[];
}

@Component({
  selector: 'app-my-payslips',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './my-payslips.component.html',
})
export class MyPayslipsComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  payslipsAvailable = signal(true);
  payslips = signal<PayslipSummary[]>([]);

  currentDetail = signal<Payslip | null>(null);
  loadingCurrent = signal(false);
  downloadingId = signal<string | null>(null);

  expandedYears = signal<Set<number>>(new Set());
  expandedPayslipId = signal<string | null>(null);
  payslipDetails = signal<Record<string, Payslip>>({});
  loadingPayslipDetail = signal<string | null>(null);

  // Newest by run date, matching the order the API already returns — the most
  // recently issued payslip, not necessarily the latest pay period (a late
  // off-cycle run for an earlier month would still surface here first).
  currentPayslip = computed<PayslipSummary | null>(() => this.payslips()[0] ?? null);

  historyPayslips = computed(() => this.payslips().slice(1));

  yearGroups = computed<PayslipYearGroup[]>(() => {
    const map = new Map<number, PayslipSummary[]>();
    for (const p of this.historyPayslips()) {
      if (!map.has(p.payPeriodYear)) map.set(p.payPeriodYear, []);
      map.get(p.payPeriodYear)!.push(p);
    }
    return [...map.entries()]
      .sort((a, b) => b[0] - a[0])
      .map(([year, items]) => ({ year, items: items.sort((a, b) => b.payPeriodMonth - a.payPeriodMonth) }));
  });

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
    } catch {
      this.profile.set(null);
    }

    if (this.profile()) {
      try {
        const payslips = await this.ess.getMyPayslips();
        this.payslips.set(payslips);

        if (payslips.length > 0) {
          this.expandedYears.set(new Set([payslips[0].payPeriodYear]));
          this.loadingCurrent.set(true);
          try {
            this.currentDetail.set(await this.ess.getMyPayslip(payslips[0].payrollRunId));
          } finally {
            this.loadingCurrent.set(false);
          }
        }
      } catch {
        this.payslipsAvailable.set(false);
      }
    }

    this.loading.set(false);
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  toggleYear(year: number): void {
    this.expandedYears.update((years) => {
      const next = new Set(years);
      if (next.has(year)) next.delete(year);
      else next.add(year);
      return next;
    });
  }

  isYearExpanded(year: number): boolean {
    return this.expandedYears().has(year);
  }

  async togglePayslip(item: PayslipSummary): Promise<void> {
    if (this.expandedPayslipId() === item.payrollRunId) {
      this.expandedPayslipId.set(null);
      return;
    }

    this.expandedPayslipId.set(item.payrollRunId);
    if (this.payslipDetails()[item.payrollRunId]) return;

    this.loadingPayslipDetail.set(item.payrollRunId);
    try {
      const detail = await this.ess.getMyPayslip(item.payrollRunId);
      this.payslipDetails.update((map) => ({ ...map, [item.payrollRunId]: detail }));
    } finally {
      this.loadingPayslipDetail.set(null);
    }
  }

  async downloadPayslip(payrollRunId: string, month: number, year: number): Promise<void> {
    this.downloadingId.set(payrollRunId);
    try {
      const fileName = `Payslip-${this.monthName(month)}-${year}.pdf`;
      await this.ess.downloadMyPayslipPdf(payrollRunId, fileName);
    } catch {
      this.toast.error('Could not download this payslip.');
    } finally {
      this.downloadingId.set(null);
    }
  }
}
