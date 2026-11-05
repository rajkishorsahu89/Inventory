import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { Employee } from '../hr/employees/employee.service';
import { EssService, Payslip, PayslipSummary, RequestSalaryRevision, SalaryStructure } from './ess.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { InputComponent } from '../../shared/components/input.component';

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

interface PayslipYearGroup {
  year: number;
  items: PayslipSummary[];
}

type StatusFilter = 'All' | 'Completed' | 'Reversed';

@Component({
  selector: 'app-my-payslips',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './my-payslips.component.html',
})
export class MyPayslipsComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);
  private readonly sanitizer = inject(DomSanitizer);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  payslipsAvailable = signal(true);
  payslips = signal<PayslipSummary[]>([]);

  currentDetail = signal<Payslip | null>(null);
  loadingCurrent = signal(false);
  downloadingId = signal<string | null>(null);

  valuesVisible = signal(false);
  selectedRunId = signal<string | null>(null);

  expandedYears = signal<Set<number>>(new Set());
  expandedPayslipId = signal<string | null>(null);
  payslipDetails = signal<Record<string, Payslip>>({});
  loadingPayslipDetail = signal<string | null>(null);

  previewMeta = signal<{ payrollRunId: string; month: number; year: number } | null>(null);
  previewLoading = signal(false);
  private previewRawUrl = signal<string | null>(null);
  previewSafeUrl = computed<SafeResourceUrl | null>(() => {
    const url = this.previewRawUrl();
    return url ? this.sanitizer.bypassSecurityTrustResourceUrl(url) : null;
  });

  // Newest by run date, matching the order the API already returns — the most
  // recently issued payslip, not necessarily the latest pay period (a late
  // off-cycle run for an earlier month would still surface here first).
  currentPayslip = computed<PayslipSummary | null>(() => this.payslips()[0] ?? null);

  selectedPayslip = computed<PayslipSummary | null>(() => {
    const id = this.selectedRunId();
    if (!id) return this.currentPayslip();
    return this.payslips().find(p => p.payrollRunId === id) ?? this.currentPayslip();
  });

  historyPayslips = computed(() => this.payslips().slice(1));

  readonly currentYear = new Date().getFullYear();
  ytdNetPay = computed(() =>
    this.payslips()
      .filter((p) => p.payPeriodYear === this.currentYear && p.runStatus !== 'Reversed')
      .reduce((sum, p) => sum + p.netPay, 0),
  );

  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Completed', label: 'Completed' },
    { value: 'Reversed', label: 'Reversed' },
  ];

  filteredHistory = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.historyPayslips().filter((p) => {
      if (status !== 'All' && p.runStatus !== status) return false;
      if (!term) return true;
      return `${this.monthName(p.payPeriodMonth)} ${p.payPeriodYear}`.toLowerCase().includes(term);
    });
  });

  yearGroups = computed<PayslipYearGroup[]>(() => {
    const map = new Map<number, PayslipSummary[]>();
    for (const p of this.filteredHistory()) {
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
          this.selectedRunId.set(payslips[0].payrollRunId);
          this.loadingCurrent.set(true);
          try {
            const detail = await this.ess.getMyPayslip(payslips[0].payrollRunId);
            this.currentDetail.set(detail);
            this.payslipDetails.update(map => ({ ...map, [payslips[0].payrollRunId]: detail }));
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

  toggleValuesVisible(): void {
    this.valuesVisible.update(v => !v);
  }

  async selectPayslip(runId: string): Promise<void> {
    this.selectedRunId.set(runId);
    if (this.payslipDetails()[runId]) {
      this.currentDetail.set(this.payslipDetails()[runId]);
      return;
    }
    this.loadingCurrent.set(true);
    try {
      const detail = await this.ess.getMyPayslip(runId);
      this.payslipDetails.update(map => ({ ...map, [runId]: detail }));
      this.currentDetail.set(detail);
    } finally {
      this.loadingCurrent.set(false);
    }
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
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
    // While actively filtering, expand every year so matches aren't hidden
    // behind a collapsed section the user never asked to close.
    if (this.search().trim() || this.statusFilter() !== 'All') return true;
    return this.expandedYears().has(year);
  }

  async openPayslipDetail(item: PayslipSummary): Promise<void> {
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

  closePayslipDetail(): void {
    this.expandedPayslipId.set(null);
  }

  async openPdfPreview(payrollRunId: string, month: number, year: number): Promise<void> {
    this.previewMeta.set({ payrollRunId, month, year });
    this.previewLoading.set(true);
    this.previewRawUrl.set(null);
    try {
      const url = await this.ess.getMyPayslipBlobUrl(payrollRunId);
      this.previewRawUrl.set(url);
    } catch {
      this.toast.error('Could not load payslip preview.');
      this.previewMeta.set(null);
    } finally {
      this.previewLoading.set(false);
    }
  }

  closePdfPreview(): void {
    const url = this.previewRawUrl();
    if (url) URL.revokeObjectURL(url);
    this.previewMeta.set(null);
    this.previewRawUrl.set(null);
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

  // Salary revision
  salaryStructure = signal<SalaryStructure | null>(null);
  showRevisionModal = signal(false);
  revisionForm = { proposedBasic: 0, proposedHra: 0, proposedSpecialAllowance: 0, effectiveFrom: '', reason: '' };
  revisionSubmitting = signal(false);
  revisionError = signal('');

  get revisionProposedGross(): number {
    return (this.revisionForm.proposedBasic || 0) + (this.revisionForm.proposedHra || 0) + (this.revisionForm.proposedSpecialAllowance || 0);
  }

  async openRevisionModal(): Promise<void> {
    if (!this.salaryStructure()) {
      try {
        const s = await this.ess.getMySalaryStructure();
        this.salaryStructure.set(s);
        if (s) {
          this.revisionForm.proposedBasic = s.basic;
          this.revisionForm.proposedHra = s.hra;
          this.revisionForm.proposedSpecialAllowance = s.specialAllowance;
        }
      } catch {
        this.toast.error('Could not load salary structure.');
        return;
      }
    } else {
      const s = this.salaryStructure()!;
      this.revisionForm.proposedBasic = s.basic;
      this.revisionForm.proposedHra = s.hra;
      this.revisionForm.proposedSpecialAllowance = s.specialAllowance;
    }
    this.revisionForm.effectiveFrom = new Date().toISOString().slice(0, 10);
    this.revisionForm.reason = '';
    this.revisionError.set('');
    this.showRevisionModal.set(true);
  }

  closeRevisionModal(): void {
    this.showRevisionModal.set(false);
  }

  async submitRevision(): Promise<void> {
    if (!this.revisionForm.reason.trim()) {
      this.revisionError.set('Please provide a reason for the revision request.');
      return;
    }
    this.revisionSubmitting.set(true);
    this.revisionError.set('');
    try {
      await this.ess.requestSalaryRevision({
        proposedBasic: Number(this.revisionForm.proposedBasic),
        proposedHra: Number(this.revisionForm.proposedHra),
        proposedSpecialAllowance: Number(this.revisionForm.proposedSpecialAllowance),
        effectiveFrom: this.revisionForm.effectiveFrom,
        reason: this.revisionForm.reason.trim(),
      });
      this.toast.success('Salary revision request submitted.');
      this.showRevisionModal.set(false);
    } catch {
      this.revisionError.set('Could not submit revision request — please try again.');
    } finally {
      this.revisionSubmitting.set(false);
    }
  }
}
