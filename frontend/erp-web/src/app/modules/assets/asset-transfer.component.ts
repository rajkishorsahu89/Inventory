import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { UserPermissionsStore } from '../../core/auth/user-permissions.store';
import { ToastService } from '../../core/toast/toast.service';
import { Asset, AssetBranchLookup, AssetEmployeeLookup, AssetTransferRequest, AssetsService, CreateTransferRequest } from './assets.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'primary',
  Rejected: 'danger',
  Completed: 'success',
};

@Component({
  selector: 'app-asset-transfer',
  standalone: true,
  imports: [
    DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent,
    SkeletonComponent, TableToolbarComponent,
  ],
  templateUrl: './asset-transfer.component.html',
})
export class AssetTransferComponent implements OnInit {
  private readonly svc = inject(AssetsService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  protected readonly permissions = inject(UserPermissionsStore);
  readonly canApprove = computed(() => this.permissions.hasPermission('FixedAsset.ApproveTransfer'));

  requests = signal<AssetTransferRequest[]>([]);
  assets = signal<Asset[]>([]);
  employees = signal<AssetEmployeeLookup[]>([]);
  branches = signal<AssetBranchLookup[]>([]);
  loading = signal(true);

  search = signal('');
  statusFilter = signal<string>('');
  readonly statusFilterOptions = [
    { value: '', label: 'All' },
    { value: 'Pending', label: 'Pending' },
    { value: 'Approved', label: 'Approved' },
    { value: 'Rejected', label: 'Rejected' },
    { value: 'Completed', label: 'Completed' },
  ];

  showCreateModal = signal(false);
  createSaving = signal(false);
  createForm: CreateTransferRequest = { assetId: '', requestedBy: '', toLocation: '', reason: null };
  createError = signal('');

  // asset combobox
  assetSearch = signal('');
  showAssetDropdown = signal(false);
  readonly selectedAssetLabel = computed(() => {
    const a = this.assets().find(x => x.id === this.createForm.assetId);
    return a ? `${a.assetCode} — ${a.name}` : '';
  });
  readonly filteredAssets = computed(() => {
    const q = this.assetSearch().trim().toLowerCase();
    if (!q) return this.assets().slice(0, 30);
    return this.assets().filter(a =>
      a.assetCode.toLowerCase().includes(q) || a.name.toLowerCase().includes(q)
    ).slice(0, 30);
  });
  openAssetDropdown() { this.assetSearch.set(''); this.showAssetDropdown.set(true); }
  selectAsset(a: Asset) { this.createForm.assetId = a.id; this.showAssetDropdown.set(false); this.assetSearch.set(''); }
  clearAsset(e: Event) { e.stopPropagation(); this.createForm.assetId = ''; this.assetSearch.set(''); this.showAssetDropdown.set(false); }
  blurAssetInput() { setTimeout(() => this.showAssetDropdown.set(false), 150); }

  // requested-by combobox
  employeeSearch = signal('');
  showEmployeeDropdown = signal(false);
  readonly filteredEmployees = computed(() => {
    const q = this.employeeSearch().trim().toLowerCase();
    if (!q) return this.employees().slice(0, 30);
    return this.employees().filter(e =>
      `${e.firstName} ${e.lastName}`.toLowerCase().includes(q) ||
      e.employeeCode.toLowerCase().includes(q)
    ).slice(0, 30);
  });
  selectEmployee(e: AssetEmployeeLookup) {
    this.createForm.requestedBy = `${e.firstName} ${e.lastName}`;
    this.employeeSearch.set(`${e.firstName} ${e.lastName}`);
    this.showEmployeeDropdown.set(false);
  }
  blurEmployeeInput() { setTimeout(() => this.showEmployeeDropdown.set(false), 150); }

  // to-location combobox
  locationSearch = signal('');
  showLocationDropdown = signal(false);
  readonly filteredBranches = computed(() => {
    const q = this.locationSearch().trim().toLowerCase();
    if (!q) return this.branches().slice(0, 30);
    return this.branches().filter(b => b.name.toLowerCase().includes(q)).slice(0, 30);
  });
  selectBranch(b: AssetBranchLookup) {
    this.createForm.toLocation = b.name;
    this.locationSearch.set(b.name);
    this.showLocationDropdown.set(false);
  }
  blurLocationInput() { setTimeout(() => this.showLocationDropdown.set(false), 150); }

  actioningRequest = signal<{ req: AssetTransferRequest; action: 'approve' | 'reject' | 'complete' } | null>(null);
  actionForm = { reason: '' };
  actionSaving = signal(false);

  readonly filtered = computed(() => {
    const q = this.search().trim().toLowerCase();
    const s = this.statusFilter();
    return this.requests().filter(r => {
      if (s && r.status !== s) return false;
      if (!q) return true;
      return r.assetCode.toLowerCase().includes(q)
        || r.assetName.toLowerCase().includes(q)
        || r.requestedBy.toLowerCase().includes(q)
        || (r.toLocation?.toLowerCase().includes(q) ?? false)
        || (r.fromLocation?.toLowerCase().includes(q) ?? false);
    });
  });

  statusTone(s: string): BadgeTone { return STATUS_TONES[s] ?? 'neutral'; }

  async ngOnInit() {
    await this.refresh();
    this.handleQueryParams();
  }

  private handleQueryParams() {
    const params = this.route.snapshot.queryParamMap;
    const action = params.get('action') as 'approve' | 'reject' | null;
    const transferId = params.get('transfer');
    if (!action || !transferId) return;
    const req = this.requests().find(r => r.id === transferId);
    if (req && req.status === 'Pending' && this.canApprove() && (action === 'approve' || action === 'reject')) {
      this.startAction(req, action);
    }
  }

  async refresh() {
    this.loading.set(true);
    try {
      const [requests, assets, employees, branches] = await Promise.all([
        this.svc.getTransferRequests(), this.svc.getAssets(),
        this.svc.getEmployeeLookup(), this.svc.getBranchLookup(),
      ]);
      this.requests.set(requests);
      this.assets.set(assets);
      this.employees.set(employees);
      this.branches.set(branches);
    } catch { this.toast.error('Failed to load transfer requests.'); }
    finally { this.loading.set(false); }
  }

  openCreate() {
    this.createForm = { assetId: '', requestedBy: '', toLocation: '', reason: null };
    this.assetSearch.set(''); this.showAssetDropdown.set(false);
    this.employeeSearch.set(''); this.showEmployeeDropdown.set(false);
    this.locationSearch.set(''); this.showLocationDropdown.set(false);
    this.createError.set('');
    this.showCreateModal.set(true);
  }

  async saveCreate() {
    if (!this.createForm.assetId || !this.createForm.requestedBy.trim() || !this.createForm.toLocation.trim()) {
      this.createError.set('Asset, Requested By and To Location are required.');
      return;
    }
    this.createSaving.set(true);
    try {
      await this.svc.createTransferRequest(this.createForm);
      this.toast.success('Transfer request submitted.');
      this.showCreateModal.set(false);
      await this.refresh();
    } catch { this.createError.set('Could not submit request.'); }
    finally { this.createSaving.set(false); }
  }

  startAction(req: AssetTransferRequest, action: 'approve' | 'reject' | 'complete') {
    this.actioningRequest.set({ req, action });
    this.actionForm = { reason: '' };
  }

  async saveAction() {
    const ar = this.actioningRequest();
    if (!ar) return;
    this.actionSaving.set(true);
    try {
      if (ar.action === 'approve') await this.svc.approveTransfer(ar.req.id);
      else if (ar.action === 'reject') await this.svc.rejectTransfer(ar.req.id, this.actionForm.reason);
      else await this.svc.completeTransfer(ar.req.id);
      const labels: Record<string, string> = { approve: 'approved', reject: 'rejected', complete: 'completed' };
      this.toast.success(`Transfer ${labels[ar.action]}.`);
      this.actioningRequest.set(null);
      await this.refresh();
    } catch { this.toast.error('Could not perform action.'); }
    finally { this.actionSaving.set(false); }
  }
}
