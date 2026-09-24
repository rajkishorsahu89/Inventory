import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { ASSET_CONDITION_OPTIONS } from './asset-form.component';
import { Asset, AssetService } from './asset.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Available: 'success',
  Issued: 'warning',
  Damaged: 'danger',
  Retired: 'neutral',
};

@Component({
  selector: 'app-assets',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    TableToolbarComponent,
  ],
  templateUrl: './assets.component.html',
})
export class AssetsComponent implements OnInit {
  private readonly assetService = inject(AssetService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly conditionOptions = ASSET_CONDITION_OPTIONS;

  assets = signal<Asset[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');

  filteredAssets = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.assets();
    return this.assets().filter((a) => {
      const haystack = `${a.name} ${a.assetTag} ${a.category} ${a.serialNumber ?? ''} ${a.currentEmployeeName ?? ''}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  issuingAssetId = signal<string | null>(null);
  issueEmployeeId = '';

  returningAssetId = signal<string | null>(null);
  returnCondition = 'Good';

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [assets, employees] = await Promise.all([this.assetService.getAll(), this.employeeService.getAll()]);
      this.assets.set(assets);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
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
