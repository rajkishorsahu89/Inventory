import { Component, OnInit, computed, inject, signal } from '@angular/core';
import QRCode from 'qrcode';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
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
import { ToastService } from '../../core/toast/toast.service';
import {
  Asset, AssetAssignmentHistory, AssetDepreciation, AssetMaintenance,
  AssetsService, CreateMaintenanceRequest, DisposeAssetRequest, RevalueAssetRequest,
} from './assets.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { AssetService as HrAssetService, Asset as HrAsset } from '../hr/assets/asset.service';
import { Employee, EmployeeService } from '../hr/employees/employee.service';
import { MaintenanceService, MaintenanceWorkOrder } from '../maintenance/maintenance.service';

const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const MONTH_OPTIONS: SelectOption[] = MONTH_NAMES.map((m, i) => ({ value: String(i + 1), label: m }));

const MAINTENANCE_STATUS_OPTIONS: SelectOption[] = [
  { value: 'Scheduled', label: 'Scheduled' },
  { value: 'InProgress', label: 'In Progress' },
  { value: 'Completed', label: 'Completed' },
  { value: 'Cancelled', label: 'Cancelled' },
];

type Tab = 'overview' | 'maintenance' | 'depreciation' | 'assignments' | 'schedule';

@Component({
  selector: 'app-asset-detail',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, ModalComponent, PageHeaderComponent,
    SelectComponent, SkeletonComponent, OrgCurrencyPipe,
  ],
  templateUrl: './asset-detail.component.html',
})
export class AssetDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly assetsService = inject(AssetsService);
  private readonly hrAssetService = inject(HrAssetService);
  private readonly employeeService = inject(EmployeeService);
  private readonly maintenanceSvc = inject(MaintenanceService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly monthOptions = MONTH_OPTIONS;
  readonly maintenanceStatusOptions = MAINTENANCE_STATUS_OPTIONS;

  assetId = signal('');
  asset = signal<Asset | null>(null);
  linkedHrAsset = signal<HrAsset | null>(null);
  loading = signal(true);

  activeTab = signal<Tab>('overview');

  // Maintenance
  maintenanceLogs = signal<AssetMaintenance[]>([]);
  linkedWorkOrders = signal<MaintenanceWorkOrder[]>([]);
  maintenanceLoading = signal(false);
  maintenanceLoaded = signal(false);
  showAddMaintenanceModal = signal(false);
  editingMaintenanceId = signal<string | null>(null);
  deletingMaintenanceId = signal<string | null>(null);
  deleteConfirmId = signal<string | null>(null);
  maintenanceSaving = signal(false);
  maintenanceError = signal('');
  maintenanceForm: CreateMaintenanceRequest = {
    maintenanceDate: '', description: '', vendor: null, cost: 0, status: 'Scheduled', notes: null,
  };

  // Depreciation
  depreciations = signal<AssetDepreciation[]>([]);
  depreciationLoading = signal(false);
  depreciationLoaded = signal(false);

  // Assignment history
  assignmentHistory = signal<AssetAssignmentHistory[]>([]);
  assignmentLoading = signal(false);
  assignmentLoaded = signal(false);
  employees = signal<Employee[]>([]);

  employeeIdByName = computed<Map<string, string>>(() => {
    const map = new Map<string, string>();
    for (const e of this.employees()) map.set(`${e.firstName} ${e.lastName}`, e.id);
    return map;
  });

  totalDepreciated = computed(() => this.depreciations().reduce((s, d) => s + d.amount, 0));
  depreciationPercent = computed(() => {
    const a = this.asset();
    if (!a || a.purchaseCost === 0) return 0;
    return Math.min(100, Math.round((this.totalDepreciated() / a.purchaseCost) * 100));
  });

  // Depreciation schedule projection (next 24 months from current value — kept for backwards compat)
  scheduleRows = computed(() => {
    const a = this.asset();
    if (!a) return [];
    const rows: { month: string; amount: number; closingValue: number }[] = [];
    let value = a.currentValue;
    const now = new Date();
    for (let i = 0; i < 24; i++) {
      if (value <= 0) break;
      const d = new Date(now.getFullYear(), now.getMonth() + i);
      let amount: number;
      if (a.depreciationMethod === 'StraightLine') {
        amount = Math.round((a.purchaseCost / (a.usefulLifeYears * 12)) * 100) / 100;
      } else {
        amount = Math.round((value * (2 / a.usefulLifeYears) / 12) * 100) / 100;
      }
      value = Math.max(0, Math.round((value - amount) * 100) / 100);
      rows.push({
        month: `${MONTH_NAMES[d.getMonth()]} ${d.getFullYear()}`,
        amount,
        closingValue: value,
      });
    }
    return rows;
  });

  // Full timeline: past actual vs projected + future projected (from purchase date to end of useful life)
  fullDepreciationRows = computed(() => {
    const a = this.asset();
    if (!a) return [];
    const actuals = this.depreciations();
    const purchaseDate = new Date(a.purchaseDate);
    const totalMonths = a.usefulLifeYears * 12;
    const now = new Date();
    const nowYear = now.getFullYear();
    const nowMonthZero = now.getMonth();

    type FullRow = {
      label: string; year: number; month: number;
      projected: number; projectedClosing: number;
      actual: number | null;
      gap: number | null;       // actual − projected; null when no actual
      type: 'past' | 'current' | 'future';
    };
    const rows: FullRow[] = [];
    let projValue = a.purchaseCost;

    for (let i = 0; i < totalMonths; i++) {
      if (projValue <= 0) break;
      const d = new Date(purchaseDate.getFullYear(), purchaseDate.getMonth() + i);
      const yr = d.getFullYear();
      const mo = d.getMonth() + 1; // 1-indexed

      let projAmount: number;
      if (a.depreciationMethod === 'StraightLine') {
        projAmount = Math.round((a.purchaseCost / totalMonths) * 100) / 100;
      } else {
        projAmount = Math.round((projValue * (2 / a.usefulLifeYears) / 12) * 100) / 100;
      }
      projAmount = Math.min(projAmount, projValue);
      projValue = Math.max(0, Math.round((projValue - projAmount) * 100) / 100);

      const rowType: 'past' | 'current' | 'future' =
        yr < nowYear || (yr === nowYear && d.getMonth() < nowMonthZero) ? 'past' :
        yr === nowYear && d.getMonth() === nowMonthZero ? 'current' : 'future';

      const actualRecord = actuals.find(dep => dep.periodYear === yr && dep.periodMonth === mo);
      const actualAmt = actualRecord ? actualRecord.amount : null;

      rows.push({
        label: `${MONTH_NAMES[d.getMonth()]} ${yr}`,
        year: yr, month: mo,
        projected: projAmount,
        projectedClosing: projValue,
        actual: actualAmt,
        gap: actualAmt !== null ? Math.round((actualAmt - projAmount) * 100) / 100 : null,
        type: rowType,
      });
    }
    return rows;
  });

  totalActualDepreciated = computed(() => this.fullDepreciationRows().reduce((s, r) => s + (r.actual ?? 0), 0));
  totalProjectedDepreciated = computed(() => this.fullDepreciationRows().filter(r => r.type !== 'future').reduce((s, r) => s + r.projected, 0));
  scheduleHasActuals = computed(() => this.fullDepreciationRows().some(r => r.actual !== null));

  async ngOnInit(): Promise<void> {
    this.assetId.set(this.route.snapshot.paramMap.get('id') ?? '');
    await this.loadAsset();
  }

  async loadAsset(): Promise<void> {
    this.loading.set(true);
    try {
      const [assetResult, hrAssetsResult] = await Promise.allSettled([
        this.assetsService.getAsset(this.assetId()),
        this.hrAssetService.getAll(),
      ]);
      if (assetResult.status === 'rejected') {
        this.toast.error('Asset not found.');
        this.router.navigate(['/assets']);
        return;
      }
      const a = assetResult.value;
      this.asset.set(a);
      if (a.hrAssetId && hrAssetsResult.status === 'fulfilled') {
        this.linkedHrAsset.set(hrAssetsResult.value.find((h) => h.id === a.hrAssetId) ?? null);
      }
    } finally {
      this.loading.set(false);
    }
  }

  async switchTab(tab: Tab): Promise<void> {
    this.activeTab.set(tab);
    if (tab === 'maintenance' && !this.maintenanceLoaded()) await this.loadMaintenance();
    if (tab === 'depreciation' && !this.depreciationLoaded()) await this.loadDepreciations();
    if (tab === 'assignments' && !this.assignmentLoaded()) await this.loadAssignments();
    if (tab === 'schedule' && !this.depreciationLoaded()) await this.loadDepreciations();
  }

  async loadMaintenance(): Promise<void> {
    this.maintenanceLoading.set(true);
    try {
      this.maintenanceLogs.set(await this.assetsService.getMaintenanceLogs(this.assetId()));
      this.maintenanceLoaded.set(true);
      // Best-effort: load linked work orders from Maintenance module without blocking
      this.maintenanceSvc.getWorkOrdersByAsset(this.assetId())
        .then(wo => this.linkedWorkOrders.set(wo))
        .catch(() => {});
    } finally {
      this.maintenanceLoading.set(false);
    }
  }

  async loadDepreciations(): Promise<void> {
    this.depreciationLoading.set(true);
    try {
      this.depreciations.set(await this.assetsService.getDepreciations(this.assetId()));
      this.depreciationLoaded.set(true);
    } finally {
      this.depreciationLoading.set(false);
    }
  }

  async loadAssignments(): Promise<void> {
    this.assignmentLoading.set(true);
    try {
      const [history, employees] = await Promise.allSettled([
        this.assetsService.getAssignmentHistory(this.assetId()),
        this.employeeService.getAll(),
      ]);
      if (history.status === 'fulfilled') this.assignmentHistory.set(history.value);
      if (employees.status === 'fulfilled') this.employees.set(employees.value);
      this.assignmentLoaded.set(true);
    } finally {
      this.assignmentLoading.set(false);
    }
  }

  // Maintenance CRUD
  openAddMaintenance(): void {
    const today = new Date().toISOString().substring(0, 10);
    this.maintenanceForm = { maintenanceDate: today, description: '', vendor: null, cost: 0, status: 'Scheduled', notes: null };
    this.maintenanceError.set('');
    this.editingMaintenanceId.set(null);
    this.showAddMaintenanceModal.set(true);
  }

  openEditMaintenance(log: AssetMaintenance): void {
    this.maintenanceForm = {
      maintenanceDate: log.maintenanceDate.substring(0, 10),
      description: log.description,
      vendor: log.vendor,
      cost: log.cost,
      status: log.status,
      notes: log.notes,
    };
    this.maintenanceError.set('');
    this.editingMaintenanceId.set(log.id);
    this.showAddMaintenanceModal.set(true);
  }

  async submitMaintenance(): Promise<void> {
    this.maintenanceSaving.set(true);
    this.maintenanceError.set('');
    try {
      const req: CreateMaintenanceRequest = {
        ...this.maintenanceForm,
        vendor: this.maintenanceForm.vendor?.trim() || null,
        notes: this.maintenanceForm.notes?.trim() || null,
      };
      const editId = this.editingMaintenanceId();
      if (editId) {
        await this.assetsService.updateMaintenanceLog(editId, req);
        this.toast.success('Maintenance log updated.');
      } else {
        await this.assetsService.createMaintenanceLog(this.assetId(), req);
        this.toast.success('Maintenance log added.');
      }
      this.showAddMaintenanceModal.set(false);
      await this.loadMaintenance();
    } catch {
      this.maintenanceError.set('Could not save maintenance log.');
    } finally {
      this.maintenanceSaving.set(false);
    }
  }

  async confirmDeleteMaintenance(): Promise<void> {
    const id = this.deleteConfirmId();
    if (!id) return;
    this.deletingMaintenanceId.set(id);
    this.deleteConfirmId.set(null);
    try {
      await this.assetsService.deleteMaintenanceLog(id);
      await this.loadMaintenance();
      this.toast.info('Maintenance log deleted.');
    } catch {
      this.toast.error('Could not delete maintenance log.');
    } finally {
      this.deletingMaintenanceId.set(null);
    }
  }

  // Helpers
  statusTone(status: string): BadgeTone {
    const tones: Record<string, BadgeTone> = {
      Active: 'success', Disposed: 'neutral', UnderMaintenance: 'warning',
    };
    return tones[status] ?? 'neutral';
  }

  statusLabel(status: string): string {
    return status === 'UnderMaintenance' ? 'Under Maintenance' : status;
  }

  maintenanceTone(status: string): BadgeTone {
    const tones: Record<string, BadgeTone> = {
      Scheduled: 'primary', InProgress: 'warning', Completed: 'success', Cancelled: 'neutral',
    };
    return tones[status] ?? 'neutral';
  }

  maintenanceLabel(status: string): string {
    return status === 'InProgress' ? 'In Progress' : status;
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  depreciationMethodLabel(method: string): string {
    return method === 'StraightLine' ? 'Straight Line' : 'Declining Balance';
  }

  daysUntil(dateStr: string | null): number | null {
    if (!dateStr) return null;
    const diff = new Date(dateStr).getTime() - Date.now();
    return Math.ceil(diff / (1000 * 60 * 60 * 24));
  }

  durationDays(from: string, to: string): number {
    return Math.ceil((new Date(to).getTime() - new Date(from).getTime()) / 86400000);
  }

  expiryTone(dateStr: string | null): BadgeTone {
    const days = this.daysUntil(dateStr);
    if (days === null) return 'neutral';
    if (days < 0) return 'danger';
    if (days < 30) return 'warning';
    return 'success';
  }

  async printLabel(): Promise<void> {
    const a = this.asset();
    if (!a) return;
    const qrDataUrl = await QRCode.toDataURL(a.assetCode, { width: 160, margin: 1 });
    const win = window.open('', '_blank', 'width=400,height=320');
    if (!win) return;
    const purchased = new Date(a.purchaseDate).toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' });
    win.document.write(`<!doctype html><html><head><meta charset="utf-8">
<title>Asset Label — ${a.assetCode}</title>
<style>
  * { margin: 0; padding: 0; box-sizing: border-box; }
  body { font-family: system-ui, sans-serif; background: #fff; color: #111; }
  .label { display: flex; align-items: center; gap: 16px; border: 2px solid #111; border-radius: 6px; padding: 16px; width: 360px; }
  .qr img { display: block; width: 120px; height: 120px; }
  .info { flex: 1; }
  .code { font-family: monospace; font-size: 13px; font-weight: 700; letter-spacing: .5px; color: #555; margin-bottom: 4px; }
  .name { font-size: 17px; font-weight: 700; line-height: 1.25; margin-bottom: 8px; }
  .meta { font-size: 11px; color: #555; line-height: 1.6; }
  @media print { @page { size: 100mm 60mm; margin: 4mm; } body { width: 100mm; } .label { border-radius: 0; border-width: 1px; width: 100%; } }
</style></head><body>
<div class="label">
  <div class="qr"><img src="${qrDataUrl}" /></div>
  <div class="info">
    <div class="code">${a.assetCode}</div>
    <div class="name">${a.name}</div>
    <div class="meta">
      ${a.category ? `Category: ${a.category}<br>` : ''}
      ${a.location ? `Location: ${a.location}<br>` : ''}
      Purchased: ${purchased}
    </div>
  </div>
</div>
<script>window.onload=function(){window.addEventListener(\"afterprint\",function(){window.close()});window.print()};<\/script>
</body></html>`);
    win.document.close();
  }

  downloadLabelSvg(): void {
    const a = this.asset();
    if (!a) return;
    const url = this.assetsService.getAssetLabelUrl(a.id);
    const link = document.createElement('a');
    link.href = url;
    link.download = `Label-${a.assetCode}.svg`;
    link.target = '_blank';
    link.click();
  }

  hrAssetStatusTone(status: string): BadgeTone {
    const tones: Record<string, BadgeTone> = {
      Available: 'success', Issued: 'primary', UnderRepair: 'warning', Retired: 'neutral',
    };
    return tones[status] ?? 'neutral';
  }

  // Disposal modal
  showDisposeModal = signal(false);
  disposeSaving = signal(false);
  disposeError = signal('');
  disposeForm = { disposedAt: '', proceeds: null as number | null, reason: '' };

  openDisposeModal(): void {
    this.disposeForm = { disposedAt: new Date().toISOString().substring(0, 10), proceeds: null, reason: '' };
    this.disposeError.set('');
    this.showDisposeModal.set(true);
  }

  async submitDispose(): Promise<void> {
    this.disposeSaving.set(true);
    this.disposeError.set('');
    try {
      const req: DisposeAssetRequest = {
        disposedAt: new Date(this.disposeForm.disposedAt).toISOString(),
        proceeds: this.disposeForm.proceeds,
        reason: this.disposeForm.reason.trim() || null,
      };
      await this.assetsService.disposeAsset(this.assetId(), req);
      this.showDisposeModal.set(false);
      this.toast.success('Asset disposed.');
      await this.loadAsset();
    } catch {
      this.disposeError.set('Could not dispose asset. Please try again.');
    } finally {
      this.disposeSaving.set(false);
    }
  }

  // Revaluation modal
  showRevalueModal = signal(false);
  revalueSaving = signal(false);
  revalueError = signal('');
  revalueForm = { newValue: 0, reason: '' };

  openRevalueModal(): void {
    this.revalueForm = { newValue: this.asset()?.currentValue ?? 0, reason: '' };
    this.revalueError.set('');
    this.showRevalueModal.set(true);
  }

  async submitRevalue(): Promise<void> {
    this.revalueSaving.set(true);
    this.revalueError.set('');
    try {
      const req: RevalueAssetRequest = {
        newValue: this.revalueForm.newValue,
        reason: this.revalueForm.reason.trim() || null,
      };
      await this.assetsService.revalueAsset(this.assetId(), req);
      this.showRevalueModal.set(false);
      this.toast.success('Asset revalued.');
      await this.loadAsset();
    } catch {
      this.revalueError.set('Could not revalue asset. Please try again.');
    } finally {
      this.revalueSaving.set(false);
    }
  }
}
