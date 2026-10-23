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
import { Asset, AssetCategory, AssetDepreciation, AssetsService, ImportAssetRow } from './assets.service';
import { Employee, EmployeeService } from '../hr/employees/employee.service';
import { EmployeePickerComponent } from '../../shared/components/employee-picker.component';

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


import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { AssetService as HrAssetService, Asset as HrAsset } from '../hr/assets/asset.service';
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
    TableToolbarComponent, OrgCurrencyPipe, EmployeePickerComponent, RouterLink],
  templateUrl: './assets.component.html',
})
export class AssetsComponent implements OnInit {
  private readonly assetsService = inject(AssetsService);
  private readonly employeeService = inject(EmployeeService);
  private readonly hrAssetService = inject(HrAssetService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly statusOptions = STATUS_OPTIONS;
  readonly depreciationMethodOptions = DEPRECIATION_METHOD_OPTIONS;
  readonly monthOptions = MONTH_OPTIONS;

  assets = signal<Asset[]>([]);
  categories = signal<AssetCategory[]>([]);
  employees = signal<Employee[]>([]);
  hrAssets = signal<HrAsset[]>([]);
  loading = signal(true);
  depreciationPendingCount = signal(0);
  readonly depreciationReminderDismissKey = `asset-dep-dismissed-${new Date().getFullYear()}-${new Date().getMonth() + 1}`;
  depreciationReminderDismissed = signal((() => { try { return localStorage.getItem(this.depreciationReminderDismissKey) === '1'; } catch { return false; } })());
  showDepreciationReminder = computed(() => !this.depreciationReminderDismissed() && this.depreciationPendingCount() > 0);

  categoryOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No category' },
    ...this.categories().map((c) => ({ value: c.name, label: c.name })),
  ]);

  hrAssetOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'None' },
    ...this.hrAssets().map((a) => ({ value: a.id, label: `${a.name} (${a.assetTag})` })),
  ]);

  locationSuggestions = computed<string[]>(() =>
    [...new Set(this.assets().map((a) => a.location).filter((l): l is string => !!l))].sort(),
  );
  actingId = signal<string | null>(null);
  search = signal('');
  readonly statusFilter = signal('');
  get statusFilterValue(): string { return this.statusFilter(); }
  set statusFilterValue(v: string) { this.statusFilter.set(v); }

  totalCount = computed(() => this.assets().length);
  totalValue = computed(() => this.assets().reduce((s, a) => s + a.currentValue, 0));
  underMaintenanceCount = computed(() => this.assets().filter((a) => a.status === 'UnderMaintenance').length);

  expiringAlerts = computed(() => {
    const soon = Date.now() + 30 * 24 * 60 * 60 * 1000;
    return this.assets()
      .filter((a) => a.status !== 'Disposed')
      .flatMap((a) => {
        const alerts: { asset: Asset; type: string; date: string; expired: boolean }[] = [];
        if (a.warrantyExpiry) {
          const d = new Date(a.warrantyExpiry).getTime();
          if (d <= soon) alerts.push({ asset: a, type: 'Warranty', date: a.warrantyExpiry, expired: d < Date.now() });
        }
        if (a.insuranceExpiry) {
          const d = new Date(a.insuranceExpiry).getTime();
          if (d <= soon) alerts.push({ asset: a, type: 'Insurance', date: a.insuranceExpiry, expired: d < Date.now() });
        }
        return alerts;
      })
      .sort((a, b) => new Date(a.date).getTime() - new Date(b.date).getTime());
  });

  warrantyExpiryTone(asset: Asset): BadgeTone | null {
    if (!asset.warrantyExpiry) return null;
    const d = new Date(asset.warrantyExpiry).getTime();
    if (d < Date.now()) return 'danger';
    if (d < Date.now() + 30 * 24 * 60 * 60 * 1000) return 'warning';
    return null;
  }

  insuranceExpiryTone(asset: Asset): BadgeTone | null {
    if (!asset.insuranceExpiry) return null;
    const d = new Date(asset.insuranceExpiry).getTime();
    if (d < Date.now()) return 'danger';
    if (d < Date.now() + 30 * 24 * 60 * 60 * 1000) return 'warning';
    return null;
  }

  formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' });
  }

  daysFromNow(iso: string): number {
    return Math.ceil((new Date(iso).getTime() - Date.now()) / 86400000);
  }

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
    warrantyExpiry: '', insurancePolicyNumber: '', insuranceExpiry: '',
    hrAssetId: '',
  };

  // Edit modal
  editingId = signal<string | null>(null);
  editSaving = signal(false);
  editError = signal('');
  editForm = {
    name: '', category: '', purchaseDate: '', purchaseCost: 0,
    usefulLifeYears: 5, depreciationMethod: 'StraightLine',
    location: '', assignedTo: '', status: 'Active', notes: '',
    warrantyExpiry: '', insurancePolicyNumber: '', insuranceExpiry: '',
    hrAssetId: '',
  };

  // Dispose modal
  showDisposeModal = signal(false);
  disposeTarget = signal<Asset | null>(null);
  disposeSaving = signal(false);
  disposeError = signal('');
  disposeForm = { disposedAt: '', proceeds: 0, reason: '' };

  // Revalue modal
  showRevalueModal = signal(false);
  revalueTarget = signal<Asset | null>(null);
  revalueSaving = signal(false);
  revalueError = signal('');
  revalueForm = { newValue: 0, reason: '' };

  // CSV import
  showImportModal = signal(false);
  importRows = signal<ImportAssetRow[]>([]);
  importParseError = signal('');
  importSaving = signal(false);
  importResult = signal<{ created: number; errors: string[] } | null>(null);

  openImportModal(): void {
    this.importRows.set([]);
    this.importParseError.set('');
    this.importResult.set(null);
    this.showImportModal.set(true);
  }

  onCsvFile(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = (e) => {
      try {
        const text = e.target?.result as string;
        const rows = this.parseCsv(text);
        this.importRows.set(rows);
        this.importParseError.set('');
      } catch (err: unknown) {
        this.importParseError.set(err instanceof Error ? err.message : 'Could not parse CSV.');
        this.importRows.set([]);
      }
    };
    reader.readAsText(file);
  }

  private parseCsv(text: string): ImportAssetRow[] {
    const lines = text.trim().split(/\r?\n/);
    if (lines.length < 2) throw new Error('CSV must have a header row and at least one data row.');
    const headers = lines[0].split(',').map((h) => h.trim().toLowerCase().replace(/\s+/g, '_'));
    const required = ['name', 'purchase_date', 'purchase_cost', 'useful_life_years'];
    for (const req of required) {
      if (!headers.includes(req)) throw new Error(`Missing required column: "${req}".`);
    }
    return lines.slice(1).filter((l) => l.trim()).map((line, i) => {
      const cols = line.split(',').map((c) => c.trim().replace(/^"|"$/g, ''));
      const get = (name: string) => cols[headers.indexOf(name)] ?? '';
      const cost = parseFloat(get('purchase_cost'));
      const life = parseInt(get('useful_life_years'), 10);
      if (!get('name')) throw new Error(`Row ${i + 2}: name is required.`);
      if (isNaN(cost) || cost <= 0) throw new Error(`Row ${i + 2}: purchase_cost must be a positive number.`);
      if (isNaN(life) || life <= 0) throw new Error(`Row ${i + 2}: useful_life_years must be a positive integer.`);
      return {
        name: get('name'),
        category: get('category') || null,
        purchaseDate: get('purchase_date'),
        purchaseCost: cost,
        usefulLifeYears: life,
        depreciationMethod: get('depreciation_method') || 'StraightLine',
        location: get('location') || null,
      };
    });
  }

  async submitImport(): Promise<void> {
    this.importSaving.set(true);
    try {
      const result = await this.assetsService.importAssets(this.importRows());
      this.importResult.set(result);
      if (result.created > 0) await this.refresh();
    } catch {
      this.importParseError.set('Import failed. Please try again.');
    } finally {
      this.importSaving.set(false);
    }
  }

  // PDF export
  pdfDownloading = signal(false);

  async downloadPdf(): Promise<void> {
    this.pdfDownloading.set(true);
    try {
      const blob = await this.assetsService.exportPdf();
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'Asset-Register.pdf';
      a.click();
      URL.revokeObjectURL(url);
    } catch {
      this.toast.error('Could not export PDF. Please try again.');
    } finally {
      this.pdfDownloading.set(false);
    }
  }

  // Bulk depreciation
  showBulkDepreciateModal = signal(false);
  bulkDepreciateSaving = signal(false);
  bulkDepreciateError = signal('');
  bulkDepreciateForm = { periodYear: new Date().getFullYear(), periodMonth: new Date().getMonth() + 1 };
  bulkDepreciateMonthStr = signal(String(new Date().getMonth() + 1));
  get bulkDepreciateMonthValue(): string { return this.bulkDepreciateMonthStr(); }
  set bulkDepreciateMonthValue(v: string) { this.bulkDepreciateMonthStr.set(v); }

  openBulkDepreciate(): void {
    this.bulkDepreciateForm = { periodYear: new Date().getFullYear(), periodMonth: new Date().getMonth() + 1 };
    this.bulkDepreciateMonthStr.set(String(new Date().getMonth() + 1));
    this.bulkDepreciateError.set('');
    this.showBulkDepreciateModal.set(true);
  }

  async submitBulkDepreciate(): Promise<void> {
    this.bulkDepreciateSaving.set(true);
    this.bulkDepreciateError.set('');
    try {
      const result = await this.assetsService.bulkDepreciate(
        this.bulkDepreciateForm.periodYear,
        Number(this.bulkDepreciateMonthStr()),
      );
      this.showBulkDepreciateModal.set(false);
      await this.refresh();
      this.toast.success(`Bulk depreciation complete: ${result.processed} processed, ${result.skipped} skipped.`);
    } catch {
      this.bulkDepreciateError.set('Bulk depreciation failed. Please try again.');
    } finally {
      this.bulkDepreciateSaving.set(false);
    }
  }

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

  readonly currentMonthName = MONTH_NAMES[new Date().getMonth()];

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    const now = new Date();
    try {
      const [assets, categories, employees, hrAssets, pendingCount] = await Promise.allSettled([
        this.assetsService.getAssets(),
        this.assetsService.getCategories(),
        this.employeeService.getAll(),
        this.hrAssetService.getAll(),
        this.assetsService.getDepreciationPendingCount(now.getFullYear(), now.getMonth() + 1),
      ]);
      if (assets.status === 'fulfilled') this.assets.set(assets.value);
      if (categories.status === 'fulfilled') this.categories.set(categories.value);
      if (employees.status === 'fulfilled') this.employees.set(employees.value);
      if (hrAssets.status === 'fulfilled') this.hrAssets.set(hrAssets.value);
      if (pendingCount.status === 'fulfilled') this.depreciationPendingCount.set(pendingCount.value.pendingCount);
    } finally {
      this.loading.set(false);
    }
  }

  dismissDepreciationReminder(): void {
    try { localStorage.setItem(this.depreciationReminderDismissKey, '1'); } catch { /* ignore */ }
    this.depreciationReminderDismissed.set(true);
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
      warrantyExpiry: '', insurancePolicyNumber: '', insuranceExpiry: '',
      hrAssetId: '',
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
        warrantyExpiry: this.addForm.warrantyExpiry || null,
        insurancePolicyNumber: this.addForm.insurancePolicyNumber.trim() || null,
        insuranceExpiry: this.addForm.insuranceExpiry || null,
        hrAssetId: this.addForm.hrAssetId || null,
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
      warrantyExpiry: asset.warrantyExpiry ? asset.warrantyExpiry.substring(0, 10) : '',
      insurancePolicyNumber: asset.insurancePolicyNumber ?? '',
      insuranceExpiry: asset.insuranceExpiry ? asset.insuranceExpiry.substring(0, 10) : '',
      hrAssetId: asset.hrAssetId ?? '',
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
        warrantyExpiry: this.editForm.warrantyExpiry || null,
        insurancePolicyNumber: this.editForm.insurancePolicyNumber.trim() || null,
        insuranceExpiry: this.editForm.insuranceExpiry || null,
        hrAssetId: this.editForm.hrAssetId || null,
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
    this.disposeForm = { disposedAt: new Date().toISOString().substring(0, 10), proceeds: 0, reason: '' };
    this.disposeError.set('');
    this.showDisposeModal.set(true);
  }

  async submitDispose(): Promise<void> {
    const asset = this.disposeTarget();
    if (!asset) return;
    if (!this.disposeForm.disposedAt) { this.disposeError.set('Disposal date is required.'); return; }
    this.disposeSaving.set(true);
    this.disposeError.set('');
    try {
      await this.assetsService.disposeAsset(asset.id, {
        disposedAt: this.disposeForm.disposedAt,
        proceeds: this.disposeForm.proceeds > 0 ? this.disposeForm.proceeds : null,
        reason: this.disposeForm.reason.trim() || null,
      });
      this.showDisposeModal.set(false);
      await this.refresh();
      this.toast.info(`${asset.name} disposed.`);
    } catch {
      this.disposeError.set('Could not dispose asset. Please try again.');
    } finally {
      this.disposeSaving.set(false);
    }
  }

  // Revalue
  openRevalue(asset: Asset): void {
    this.revalueTarget.set(asset);
    this.revalueForm = { newValue: asset.currentValue, reason: '' };
    this.revalueError.set('');
    this.showRevalueModal.set(true);
  }

  async submitRevalue(): Promise<void> {
    const asset = this.revalueTarget();
    if (!asset) return;
    if (!this.revalueForm.newValue || this.revalueForm.newValue <= 0) { this.revalueError.set('New value must be positive.'); return; }
    this.revalueSaving.set(true);
    this.revalueError.set('');
    try {
      await this.assetsService.revalueAsset(asset.id, {
        newValue: this.revalueForm.newValue,
        reason: this.revalueForm.reason.trim() || null,
      });
      this.showRevalueModal.set(false);
      await this.refresh();
      this.toast.success(`${asset.name} revalued to ${this.orgCurrency.symbol()}${this.revalueForm.newValue.toLocaleString('en-IN')}.`);
    } catch {
      this.revalueError.set('Could not revalue asset. Please try again.');
    } finally {
      this.revalueSaving.set(false);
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
