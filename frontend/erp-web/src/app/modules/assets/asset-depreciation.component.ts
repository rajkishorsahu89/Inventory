import { Component, Input, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { Asset, AssetDepreciation, AssetsService } from './assets.service';

const MONTH_NAMES = [
  'Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun',
  'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec',
];

const MONTH_OPTIONS: SelectOption[] = MONTH_NAMES.map((m, i) => ({ value: String(i + 1), label: m }));

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-asset-depreciation',
  standalone: true,
  imports: [
    DatePipe,
    DecimalPipe,
    FormsModule,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent, OrgCurrencyPipe],
  templateUrl: './asset-depreciation.component.html',
})
export class AssetDepreciationComponent implements OnInit {
  @Input() assetId!: string;

  private readonly assetsService = inject(AssetsService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly monthOptions = MONTH_OPTIONS;

  asset = signal<Asset | null>(null);
  depreciations = signal<AssetDepreciation[]>([]);
  loading = signal(true);

  totalDepreciated = computed(() => this.depreciations().reduce((s, d) => s + d.amount, 0));

  // Record form
  saving = signal(false);
  error = signal('');
  form = { periodYear: new Date().getFullYear(), periodMonth: new Date().getMonth() + 1, amount: 0, notes: '' };
  monthStr = signal(String(new Date().getMonth() + 1));
  get monthValue(): string { return this.monthStr(); }
  set monthValue(v: string) { this.monthStr.set(v); }

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      const [a, deps] = await Promise.all([
        this.assetsService.getAsset(this.assetId),
        this.assetsService.getDepreciations(this.assetId),
      ]);
      this.asset.set(a);
      this.depreciations.set(deps);
      this.form.amount = Math.round(this.suggestedMonthlyDepreciation() * 100) / 100;
    } finally {
      this.loading.set(false);
    }
  }

  suggestedMonthlyDepreciation(): number {
    const a = this.asset();
    if (!a || a.usefulLifeYears <= 0) return 0;
    if (a.depreciationMethod === 'StraightLine') {
      return a.purchaseCost / (a.usefulLifeYears * 12);
    }
    return (a.currentValue * (2 / a.usefulLifeYears)) / 12;
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  statusTone(status: string): BadgeTone {
    const tones: Record<string, BadgeTone> = {
      Active: 'success',
      Disposed: 'neutral',
      UnderMaintenance: 'warning',
    };
    return tones[status] ?? 'neutral';
  }

  statusLabel(status: string): string {
    if (status === 'UnderMaintenance') return 'Under Maintenance';
    return status;
  }

  depreciationLabel(method: string): string {
    return method === 'StraightLine' ? 'Straight Line' : 'Declining Balance';
  }

  async submitDepreciation(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.assetsService.recordDepreciation(this.assetId, {
        periodYear: this.form.periodYear,
        periodMonth: Number(this.monthStr()),
        amount: this.form.amount,
        notes: this.form.notes.trim() || null,
      });
      await this.load();
      this.toast.success('Depreciation recorded.');
    } catch {
      this.error.set('Could not record depreciation.');
    } finally {
      this.saving.set(false);
    }
  }
}
