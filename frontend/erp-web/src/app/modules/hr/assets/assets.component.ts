import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { ASSET_CATEGORY_OPTIONS, ASSET_CONDITION_OPTIONS, Asset, AssetService } from './asset.service';
import { AssetsService, Asset as FixedAsset } from '../../assets/assets.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Available: 'success',
  Issued: 'warning',
  Damaged: 'danger',
  Retired: 'neutral',
};

// One icon + tone per category so the list is scannable at a glance, matching
// the same treatment used for document file-type icons elsewhere.
const CATEGORY_VISUALS: Record<string, { icon: IconName; badgeClass: string }> = {
  Laptop: { icon: 'laptop', badgeClass: 'bg-primary-bg text-primary' },
  Monitor: { icon: 'laptop', badgeClass: 'bg-accent-bg text-accent' },
  Mobile: { icon: 'device-mobile', badgeClass: 'bg-success-bg text-success' },
  SimCard: { icon: 'identification', badgeClass: 'bg-warning-bg text-warning' },
  IdCard: { icon: 'identification', badgeClass: 'bg-danger-bg text-danger' },
  Other: { icon: 'briefcase', badgeClass: 'bg-surface-hover text-fg-muted' },
};
const DEFAULT_CATEGORY_VISUAL = CATEGORY_VISUALS['Other'];

type StatusFilter = 'All' | 'Available' | 'Issued' | 'Damaged' | 'Retired';

const STATUS_FILTER_OPTIONS: { value: StatusFilter; label: string }[] = [
  { value: 'All', label: 'All' },
  { value: 'Available', label: 'Available' },
  { value: 'Issued', label: 'Issued' },
  { value: 'Damaged', label: 'Damaged' },
  { value: 'Retired', label: 'Retired' },
];

@Component({
  selector: 'app-assets',
  standalone: true,
  imports: [
    FormsModule, RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent,
  ],
  templateUrl: './assets.component.html',
})
export class AssetsComponent implements OnInit {
  private readonly assetService = inject(AssetService);
  private readonly assetsService = inject(AssetsService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly conditionOptions = ASSET_CONDITION_OPTIONS;
  readonly categoryOptions = ASSET_CATEGORY_OPTIONS;
  readonly statusFilterOptions = STATUS_FILTER_OPTIONS;

  assets = signal<Asset[]>([]);
  employees = signal<Employee[]>([]);
  fixedAssets = signal<FixedAsset[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  totalCount = computed(() => this.assets().length);
  availableCount = computed(() => this.assets().filter((a) => a.status === 'Available').length);
  issuedCount = computed(() => this.assets().filter((a) => a.status === 'Issued').length);
  damagedCount = computed(() => this.assets().filter((a) => a.status === 'Damaged').length);

  filteredAssets = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.assets().filter((a) => {
      if (status !== 'All' && a.status !== status) return false;
      if (!term) return true;
      const haystack = `${a.name} ${a.assetTag} ${a.category} ${a.serialNumber ?? ''} ${a.currentEmployeeName ?? ''}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  issuingAssetId = signal<string | null>(null);
  readonly issuingAsset = computed(() => this.assets().find(a => a.id === this.issuingAssetId()) ?? null);
  issueEmployeeId = '';

  returningAssetId = signal<string | null>(null);
  readonly returningAsset = computed(() => this.assets().find(a => a.id === this.returningAssetId()) ?? null);
  returnCondition = 'Good';

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  fixedAssetOptions = computed<SelectOption[]>(() => {
    const usedTags = new Set(this.assets().map((a) => a.assetTag));
    return [
      { value: '', label: 'Select a fixed asset…' },
      ...this.fixedAssets()
        .filter((a) => a.status !== 'Disposed' && !usedTags.has(a.assetCode))
        .map((a) => ({ value: a.assetCode, label: `${a.assetCode} · ${a.name}` })),
    ];
  });

  showAddModal = signal(false);
  addSaving = signal(false);
  addError = signal('');
  addForm = { assetTag: '', name: '', category: 'Laptop', serialNumber: '', condition: 'New' };

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [assets, employees, fixedAssets] = await Promise.all([
        this.assetService.getAll(),
        this.employeeService.getAll(),
        this.assetsService.getAssets(),
      ]);
      this.assets.set(assets);
      this.employees.set(employees);
      this.fixedAssets.set(fixedAssets);
    } finally {
      this.loading.set(false);
    }
  }

  onFixedAssetSelect(assetCode: string): void {
    const fa = this.fixedAssets().find((a) => a.assetCode === assetCode);
    if (!fa) return;
    this.addForm.name = fa.name;
    const lower = (fa.category ?? '').toLowerCase();
    if (lower.includes('laptop') || lower.includes('computer') || lower.includes('notebook')) {
      this.addForm.category = 'Laptop';
    } else if (lower.includes('mobile') || lower.includes('phone')) {
      this.addForm.category = 'Mobile';
    } else if (lower.includes('monitor') || lower.includes('screen') || lower.includes('display')) {
      this.addForm.category = 'Monitor';
    } else if (lower.includes('sim')) {
      this.addForm.category = 'SimCard';
    } else if (lower.includes('id') || lower.includes('card')) {
      this.addForm.category = 'IdCard';
    } else {
      this.addForm.category = 'Other';
    }
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  categoryVisual(category: string): { icon: IconName; badgeClass: string } {
    return CATEGORY_VISUALS[category] ?? DEFAULT_CATEGORY_VISUAL;
  }

  categoryLabel(category: string): string {
    return this.categoryOptions.find((o) => o.value === category)?.label ?? category;
  }

  openAddModal(): void {
    this.addForm = { assetTag: '', name: '', category: 'Laptop', serialNumber: '', condition: 'New' };
    this.addError.set('');
    this.showAddModal.set(true);
  }

  // Called from template when the fixed-asset select changes
  onAssetTagSelect(assetCode: string): void {
    this.addForm.assetTag = assetCode;
    this.onFixedAssetSelect(assetCode);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  async submitAdd(): Promise<void> {
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.assetService.create({
        assetTag: this.addForm.assetTag.trim(),
        name: this.addForm.name.trim(),
        category: this.addForm.category,
        serialNumber: this.addForm.serialNumber.trim() || null,
        condition: this.addForm.condition,
      });
      this.showAddModal.set(false);
      await this.refresh();
      this.toast.success(`${this.addForm.name} added.`);
    } catch {
      this.addError.set('Could not add this asset — the asset tag may already be in use.');
    } finally {
      this.addSaving.set(false);
    }
  }

  startIssue(asset: Asset): void {
    this.returningAssetId.set(null);
    this.issuingAssetId.set(asset.id);
    this.issueEmployeeId = this.employeeOptions()[0]?.value ?? '';
  }

  async confirmIssue(asset: Asset): Promise<void> {
    if (!this.issueEmployeeId) return;

    this.actingId.set(asset.id);
    try {
      await this.assetService.issue(asset.id, this.issueEmployeeId);
      this.issuingAssetId.set(null);
      await this.refresh();
      this.toast.success(`${asset.name} issued.`);
    } catch {
      this.toast.error('Could not issue this asset.');
    } finally {
      this.actingId.set(null);
    }
  }

  startReturn(asset: Asset): void {
    this.issuingAssetId.set(null);
    this.returningAssetId.set(asset.id);
    this.returnCondition = 'Good';
  }

  async confirmReturn(asset: Asset): Promise<void> {
    this.actingId.set(asset.id);
    try {
      await this.assetService.return(asset.id, this.returnCondition);
      this.returningAssetId.set(null);
      await this.refresh();
      this.toast.success(`${asset.name} returned.`);
    } catch {
      this.toast.error('Could not return this asset.');
    } finally {
      this.actingId.set(null);
    }
  }

  async retire(asset: Asset): Promise<void> {
    this.actingId.set(asset.id);
    try {
      await this.assetService.retire(asset.id);
      await this.refresh();
      this.toast.info(`${asset.name} retired.`);
    } catch {
      this.toast.error('Could not retire this asset — return it first if it is currently issued.');
    } finally {
      this.actingId.set(null);
    }
  }

  async markRepaired(asset: Asset): Promise<void> {
    this.actingId.set(asset.id);
    try {
      await this.assetService.markRepaired(asset.id);
      await this.refresh();
      this.toast.success(`${asset.name} marked as repaired and available again.`);
    } catch {
      this.toast.error('Could not mark this asset as repaired.');
    } finally {
      this.actingId.set(null);
    }
  }

  cancelAction(): void {
    this.issuingAssetId.set(null);
    this.returningAssetId.set(null);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
