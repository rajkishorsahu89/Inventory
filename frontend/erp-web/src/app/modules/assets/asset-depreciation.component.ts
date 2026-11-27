import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { Asset, AssetDepreciation, AssetsService, DepreciationScheduleLine } from './assets.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const MONTH_OPTIONS: SelectOption[] = MONTH_NAMES.map((m, i) => ({ value: String(i + 1), label: m }));

interface AssetDepreciationRow {
  asset: Asset;
  lastDepreciation: AssetDepreciation | null;
  totalDepreciated: number;
  depreciationPercent: number;
  monthsBehind: number;
}

@Component({
  selector: 'app-asset-depreciation',
  standalone: true,
  imports: [
    DecimalPipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, ModalComponent, PageHeaderComponent,
    SelectComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
    OrgCurrencyPipe,
  ],
  templateUrl: './asset-depreciation.component.html',
})
export class AssetDepreciationComponent implements OnInit {
  private readonly assetsService = inject(AssetsService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly monthOptions = MONTH_OPTIONS;

  loading = signal(true);
  rows = signal<AssetDepreciationRow[]>([]);
  search = signal('');

  totalCurrentValue = computed(() => this.rows().reduce((s, r) => s + r.asset.currentValue, 0));
  totalDepreciated = computed(() => this.rows().reduce((s, r) => s + r.totalDepreciated, 0));
  behindCount = computed(() => this.rows().filter((r) => r.monthsBehind > 0 && r.asset.status === 'Active').length);

  filteredRows = computed(() => {
    const term = this.search().toLowerCase().trim();
    if (!term) return this.rows();
    return this.rows().filter((r) =>
      `${r.asset.name} ${r.asset.assetCode} ${r.asset.category ?? ''}`.toLowerCase().includes(term),
    );
  });

  // Quick-depreciate modal (single asset)
  quickDepreciateRow = signal<AssetDepreciationRow | null>(null);
  quickSaving = signal(false);
  quickError = signal('');
  quickForm = { periodYear: new Date().getFullYear(), periodMonth: new Date().getMonth() + 1, amount: 0, notes: '' };
  quickMonthStr = signal(String(new Date().getMonth() + 1));
  get quickMonthValue(): string { return this.quickMonthStr(); }
  set quickMonthValue(v: string) { this.quickMonthStr.set(v); }

  // Bulk depreciate modal
  showBulkModal = signal(false);
  bulkSaving = signal(false);
  bulkError = signal('');
  bulkForm = { periodYear: new Date().getFullYear(), periodMonth: new Date().getMonth() + 1 };
  bulkMonthStr = signal(String(new Date().getMonth() + 1));
  get bulkMonthValue(): string { return this.bulkMonthStr(); }
  set bulkMonthValue(v: string) { this.bulkMonthStr.set(v); }

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      const assets = await this.assetsService.getAssets();
      const active = assets.filter((a) => a.status !== 'Disposed');

      const depsByAsset = await Promise.all(
        active.map((a) => this.assetsService.getDepreciations(a.id)),
      );

      const now = new Date();
      const currentYearMonth = now.getFullYear() * 12 + now.getMonth();

      const rows: AssetDepreciationRow[] = active.map((asset, i) => {
        const deps = depsByAsset[i];
        const sorted = [...deps].sort((a, b) =>
          b.periodYear !== a.periodYear ? b.periodYear - a.periodYear : b.periodMonth - a.periodMonth,
        );
        const last = sorted[0] ?? null;
        const totalDep = deps.reduce((s, d) => s + d.amount, 0);
        const depPct = asset.purchaseCost > 0 ? Math.min(100, Math.round((totalDep / asset.purchaseCost) * 100)) : 0;

        // How many months since the last depreciation (or since purchase)
        let monthsBehind = 0;
        if (asset.status === 'Active' && asset.currentValue > 0) {
          const lastYM = last
            ? last.periodYear * 12 + (last.periodMonth - 1)
            : new Date(asset.purchaseDate).getFullYear() * 12 + new Date(asset.purchaseDate).getMonth();
          monthsBehind = Math.max(0, currentYearMonth - lastYM - 1);
        }

        return { asset, lastDepreciation: last, totalDepreciated: totalDep, depreciationPercent: depPct, monthsBehind };
      });

      rows.sort((a, b) => b.monthsBehind - a.monthsBehind);
      this.rows.set(rows);
    } finally {
      this.loading.set(false);
    }
  }

  openQuickDepreciate(row: AssetDepreciationRow): void {
    const a = row.asset;
    const amount = a.depreciationMethod === 'StraightLine'
      ? Math.round((a.purchaseCost / (a.usefulLifeYears * 12)) * 100) / 100
      : Math.round((a.currentValue * (2 / a.usefulLifeYears) / 12) * 100) / 100;

    const now = new Date();
    this.quickForm = { periodYear: now.getFullYear(), periodMonth: now.getMonth() + 1, amount, notes: '' };
    this.quickMonthStr.set(String(now.getMonth() + 1));
    this.quickError.set('');
    this.quickDepreciateRow.set(row);
  }

  async submitQuickDepreciate(): Promise<void> {
    const row = this.quickDepreciateRow();
    if (!row) return;
    this.quickSaving.set(true);
    this.quickError.set('');
    try {
      await this.assetsService.recordDepreciation(row.asset.id, {
        periodYear: this.quickForm.periodYear,
        periodMonth: Number(this.quickMonthStr()),
        amount: this.quickForm.amount,
        notes: this.quickForm.notes.trim() || null,
      });
      this.quickDepreciateRow.set(null);
      await this.load();
      this.toast.success(`Depreciation recorded for ${row.asset.name}.`);
    } catch {
      this.quickError.set('Could not record depreciation.');
    } finally {
      this.quickSaving.set(false);
    }
  }

  openBulkModal(): void {
    const now = new Date();
    this.bulkForm = { periodYear: now.getFullYear(), periodMonth: now.getMonth() + 1 };
    this.bulkMonthStr.set(String(now.getMonth() + 1));
    this.bulkError.set('');
    this.showBulkModal.set(true);
  }

  async submitBulkDepreciate(): Promise<void> {
    this.bulkSaving.set(true);
    this.bulkError.set('');
    try {
      const result = await this.assetsService.bulkDepreciate(
        this.bulkForm.periodYear,
        Number(this.bulkMonthStr()),
      );
      this.showBulkModal.set(false);
      await this.load();
      this.toast.success(`Bulk done: ${result.processed} processed, ${result.skipped} skipped.`);
    } catch {
      this.bulkError.set('Bulk depreciation failed. Please try again.');
    } finally {
      this.bulkSaving.set(false);
    }
  }

  // Schedule preview
  previewRow = signal<AssetDepreciationRow | null>(null);
  scheduleLines = signal<DepreciationScheduleLine[]>([]);
  scheduleLoading = signal(false);

  async openSchedulePreview(row: AssetDepreciationRow): Promise<void> {
    this.previewRow.set(row);
    this.scheduleLoading.set(true);
    try {
      this.scheduleLines.set(await this.assetsService.getDepreciationSchedulePreview(row.asset.id));
    } catch { this.toast.error('Could not load preview.'); }
    finally { this.scheduleLoading.set(false); }
  }

  monthName2(y: number, m: number): string { return `${MONTH_NAMES[m - 1]} ${y}`; }

  async downloadSchedule(row: AssetDepreciationRow): Promise<void> {
    try {
      const blob = await this.assetsService.downloadDepreciationSchedulePdf(row.asset.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = `Depreciation-${row.asset.assetCode}.pdf`; a.click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    } catch { this.toast.error('Could not download schedule.'); }
  }

  monthName(m: number): string { return MONTH_NAMES[m - 1] ?? String(m); }

  behindTone(months: number): BadgeTone {
    if (months === 0) return 'success';
    if (months <= 2) return 'warning';
    return 'danger';
  }

  statusTone(status: string): BadgeTone {
    const map: Record<string, BadgeTone> = { Active: 'success', UnderMaintenance: 'warning', Disposed: 'neutral' };
    return map[status] ?? 'neutral';
  }
}
