import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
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
import { Asset, AssetDepreciation, AssetsService } from './assets.service';

const MONTH_NAMES = [
  'Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun',
  'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec',
];

const STATUS_TONES: Record<string, BadgeTone> = {
  Active: 'success',
  Disposed: 'neutral',
  UnderMaintenance: 'warning',
};

const STATUS_OPTIONS: SelectOption[] = [
  { value: 'Active', label: 'Active' },
  { value: 'UnderMaintenance', label: 'Under Maintenance' },
  { value: 'Disposed', label: 'Disposed' },
];

const DEPRECIATION_METHOD_OPTIONS: SelectOption[] = [
  { value: 'StraightLine', label: 'Straight Line' },
  { value: 'DecliningBalance', label: 'Declining Balance' },
];

const MONTH_OPTIONS: SelectOption[] = MONTH_NAMES.map((m, i) => ({ value: String(i + 1), label: m }));

const DISPOSAL_METHOD_OPTIONS: SelectOption[] = [
  { value: 'Sold', label: 'Sold' },
  { value: 'Scrapped', label: 'Scrapped' },
  { value: 'Donated', label: 'Donated' },
  { value: 'Written Off', label: 'Written Off' },
];

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-assets',
  standalone: true,
  imports: [
    DecimalPipe,
    FormsModule,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    ModalComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent, OrgCurrencyPipe],
  templateUrl: './assets.component.html',
})
export class AssetsComponent implements OnInit {
  private readonly assetsService = inject(AssetsService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly statusOptions = STATUS_OPTIONS;
  readonly depreciationMethodOptions = DEPRECIATION_METHOD_OPTIONS;
  readonly monthOptions = MONTH_OPTIONS;

  assets = signal<Asset[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  readonly statusFilter = signal('');
  get statusFilterValue(): string { return this.statusFilter(); }
  set statusFilterValue(v: string) { this.statusFilter.set(v); }

  totalCount = computed(() => this.assets().length);
  totalValue = computed(() => this.assets().reduce((s, a) => s + a.currentValue, 0));
  underMaintenanceCount = computed(() => this.assets().filter((a) => a.status === 'UnderMaintenance').length);

  statusFilterOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'All statuses' },
    ...STATUS_OPTIONS,
  ]);

  filteredAssets = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.assets().filter((a) => {
      if (status && a.status !== status) return false;
      if (!term) return true;
      return `${a.name} ${a.assetCode} ${a.category ?? ''} ${a.location ?? ''} ${a.assignedTo ?? ''}`.toLowerCase().includes(term);
    });
  });

  // Add modal
  showAddModal = signal(false);
  addSaving = signal(false);
  addError = signal('');
  addForm = {
    name: '', category: '', purchaseDate: '', purchaseCost: 0,
    usefulLifeYears: 5, depreciationMethod: 'StraightLine',
    location: '', assignedTo: '', notes: '',
  };

  // Edit modal
  editingId = signal<string | null>(null);
  editSaving = signal(false);
  editError = signal('');
  editForm = {
    name: '', category: '', purchaseDate: '', purchaseCost: 0,
    usefulLifeYears: 5, depreciationMethod: 'StraightLine',
    location: '', assignedTo: '', status: 'Active', notes: '',
  };

  // Dispose modal
  showDisposeModal = signal(false);
  disposeTarget = signal<Asset | null>(null);
  disposeSaving = signal(false);
  disposeError = signal('');
  readonly disposalMethodOptions = DISPOSAL_METHOD_OPTIONS;
  disposeForm = { method: 'Scrapped', saleProceeds: 0, notes: '' };

  // Depreciation panel
  depreciatingAssetId = signal<string | null>(null);
  depreciatingAsset = computed(() => this.assets().find((a) => a.id === this.depreciatingAssetId()) ?? null);
  depreciations = signal<AssetDepreciation[]>([]);
  depreciateSaving = signal(false);
  depreciateError = signal('');
  depreciateForm = { periodYear: new Date().getFullYear(), periodMonth: new Date().getMonth() + 1, amount: 0, notes: '' };
  depreciateMonthStr = signal(String(new Date().getMonth() + 1));
  get depreciateMonthValue(): string { return this.depreciateMonthStr(); }
  set depreciateMonthValue(v: string) { this.depreciateMonthStr.set(v); }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.assets.set(await this.assetsService.getAssets());
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  statusLabel(status: string): string {
    if (status === 'UnderMaintenance') return 'Under Maintenance';
    return status;
  }

  depreciationLabel(method: string): string {
    return method === 'StraightLine' ? 'Straight Line' : 'Declining Balance';
  }

  suggestedMonthlyDepreciation(asset: Asset): number {
    if (asset.usefulLifeYears <= 0) return 0;
    if (asset.depreciationMethod === 'StraightLine') {
      return asset.purchaseCost / (asset.usefulLifeYears * 12);
    }
    // Declining balance: 2 / usefulLife per year, apply monthly
    return (asset.currentValue * (2 / asset.usefulLifeYears)) / 12;
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  // Add
  openAddModal(): void {
    const today = new Date().toISOString().substring(0, 10);
    this.addForm = {
      name: '', category: '', purchaseDate: today, purchaseCost: 0,
      usefulLifeYears: 5, depreciationMethod: 'StraightLine',
      location: '', assignedTo: '', notes: '',
    };
    this.addError.set('');
    this.showAddModal.set(true);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  async submitAdd(): Promise<void> {
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.assetsService.createAsset({
        name: this.addForm.name.trim(),
        category: this.addForm.category.trim() || null,
        purchaseDate: this.addForm.purchaseDate,
        purchaseCost: this.addForm.purchaseCost,
        usefulLifeYears: this.addForm.usefulLifeYears,
        depreciationMethod: this.addForm.depreciationMethod,
        location: this.addForm.location.trim() || null,
        assignedTo: this.addForm.assignedTo.trim() || null,
        notes: this.addForm.notes.trim() || null,
      });
      this.showAddModal.set(false);
      await this.refresh();
      this.toast.success(`${this.addForm.name} added.`);
    } catch {
      this.addError.set('Could not add asset. Please check your inputs.');
    } finally {
      this.addSaving.set(false);
    }
  }

  // Edit
  openEditModal(asset: Asset): void {
    this.editingId.set(asset.id);
    this.editForm = {
      name: asset.name,
      category: asset.category ?? '',
      purchaseDate: asset.purchaseDate.substring(0, 10),
      purchaseCost: asset.purchaseCost,
      usefulLifeYears: asset.usefulLifeYears,
      depreciationMethod: asset.depreciationMethod,
      location: asset.location ?? '',
      assignedTo: asset.assignedTo ?? '',
      status: asset.status,
      notes: asset.notes ?? '',
    };
    this.editError.set('');
  }

  closeEditModal(): void {
    this.editingId.set(null);
  }

  async submitEdit(): Promise<void> {
    const id = this.editingId();
    if (!id) return;
    this.editSaving.set(true);
    this.editError.set('');
    try {
      await this.assetsService.updateAsset(id, {
        name: this.editForm.name.trim(),
        category: this.editForm.category.trim() || null,
        purchaseDate: this.editForm.purchaseDate,
        purchaseCost: this.editForm.purchaseCost,
        usefulLifeYears: this.editForm.usefulLifeYears,
        depreciationMethod: this.editForm.depreciationMethod,
        location: this.editForm.location.trim() || null,
        assignedTo: this.editForm.assignedTo.trim() || null,
        status: this.editForm.status,
        notes: this.editForm.notes.trim() || null,
      });
      this.editingId.set(null);
      await this.refresh();
      this.toast.success('Asset updated.');
    } catch {
      this.editError.set('Could not update asset.');
    } finally {
      this.editSaving.set(false);
    }
  }

  // Dispose
  openDispose(asset: Asset): void {
    this.disposeTarget.set(asset);
    this.disposeForm = { method: 'Scrapped', saleProceeds: 0, notes: '' };
    this.disposeError.set('');
    this.showDisposeModal.set(true);
  }

  async submitDispose(): Promise<void> {
    const asset = this.disposeTarget();
    if (!asset) return;
    this.disposeSaving.set(true);
    this.disposeError.set('');
    try {
      const disposalNote = [
        `[Disposed: ${this.disposeForm.method}]`,
        this.disposeForm.method === 'Sold' && this.disposeForm.saleProceeds > 0
          ? `Sale proceeds: ${this.orgCurrency.symbol()}${this.disposeForm.saleProceeds.toLocaleString('en-IN')}`
          : null,
        this.disposeForm.notes || null,
      ].filter(Boolean).join(' — ');

      await this.assetsService.updateAsset(asset.id, {
        name: asset.name,
        category: asset.category,
        purchaseDate: asset.purchaseDate,
        purchaseCost: asset.purchaseCost,
        usefulLifeYears: asset.usefulLifeYears,
        depreciationMethod: asset.depreciationMethod,
        location: asset.location,
        assignedTo: asset.assignedTo,
        status: 'Disposed',
        notes: asset.notes ? `${asset.notes}\n${disposalNote}` : disposalNote,
      });
      this.showDisposeModal.set(false);
      await this.refresh();
      this.toast.info(`${asset.name} disposed (${this.disposeForm.method}).`);
    } catch {
      this.disposeError.set('Could not dispose asset. Please try again.');
    } finally {
      this.disposeSaving.set(false);
    }
  }

  // Depreciation
  async openDepreciationPanel(asset: Asset): Promise<void> {
    this.depreciatingAssetId.set(asset.id);
    const suggested = Math.round(this.suggestedMonthlyDepreciation(asset) * 100) / 100;
    this.depreciateForm = {
      periodYear: new Date().getFullYear(),
      periodMonth: new Date().getMonth() + 1,
      amount: suggested,
      notes: '',
    };
    this.depreciateMonthStr.set(String(new Date().getMonth() + 1));
    this.depreciateError.set('');
    this.depreciations.set(await this.assetsService.getDepreciations(asset.id));
  }

  closeDepreciationPanel(): void {
    this.depreciatingAssetId.set(null);
    this.depreciations.set([]);
  }

  async submitDepreciation(): Promise<void> {
    const id = this.depreciatingAssetId();
    if (!id) return;
    this.depreciateSaving.set(true);
    this.depreciateError.set('');
    try {
      await this.assetsService.recordDepreciation(id, {
        periodYear: this.depreciateForm.periodYear,
        periodMonth: Number(this.depreciateMonthStr()),
        amount: this.depreciateForm.amount,
        notes: this.depreciateForm.notes.trim() || null,
      });
      await this.refresh();
      this.depreciations.set(await this.assetsService.getDepreciations(id));
      // Update suggested amount after depreciation
      const updated = this.assets().find((a) => a.id === id);
      if (updated) {
        const suggested = Math.round(this.suggestedMonthlyDepreciation(updated) * 100) / 100;
        this.depreciateForm.amount = suggested;
      }
      this.toast.success('Depreciation recorded.');
    } catch {
      this.depreciateError.set('Could not record depreciation.');
    } finally {
      this.depreciateSaving.set(false);
    }
  }
}
