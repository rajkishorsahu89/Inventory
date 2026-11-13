import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../../hr/branches/branch.service';
import { BiometricDevice, BiometricDeviceProvider, BiometricDeviceService } from './biometric-device.service';

const PAGE_SIZE = 20;

export const PROVIDERS: { value: BiometricDeviceProvider; label: string }[] = [
  { value: 'ZkTeco', label: 'ZKTeco' },
  { value: 'ESsl', label: 'eSSL' },
  { value: 'Suprema', label: 'Suprema' },
  { value: 'MatrixCosec', label: 'Matrix COSEC' },
  { value: 'RealtimeBiometrics', label: 'Realtime Biometrics' },
  { value: 'MantraSoftech', label: 'Mantra Softech' },
  { value: 'Hikvision', label: 'Hikvision' },
  { value: 'Honeywell', label: 'Honeywell' },
  { value: 'Anviz', label: 'Anviz' },
  { value: 'Virdi', label: 'Virdi' },
];

@Component({
  selector: 'app-biometric-devices',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './biometric-devices.component.html',
})
export class BiometricDevicesComponent implements OnInit {
  private readonly deviceService = inject(BiometricDeviceService);
  private readonly branchService = inject(BranchService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Organization' }];
  readonly providers = PROVIDERS;

  devices = signal<BiometricDevice[]>([]);
  branches = signal<Branch[]>([]);
  loading = signal(true);
  addingDevice = signal(false);
  togglingId = signal<string | null>(null);
  regeneratingId = signal<string | null>(null);
  syncingId = signal<string | null>(null);
  revealedToken = signal<{ deviceId: string; rawToken: string } | null>(null);

  totalCount = computed(() => this.devices().length);
  enabledCount = computed(() => this.devices().filter((d) => d.isEnabled).length);
  staleCount = computed(() => this.devices().filter((d) => d.isEnabled && d.isStale).length);

  search = signal('');
  sort = signal<SortState | null>({ key: 'label', direction: 'asc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  filteredDevices = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.devices();
    return this.devices().filter((d) => {
      const haystack = `${d.label} ${this.providerLabel(d.provider)} ${this.branchName(d.branchId)}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sortedDevices = computed(() => {
    const state = this.sort();
    const list = [...this.filteredDevices()];
    if (!state) return list;

    const direction = state.direction === 'asc' ? 1 : -1;
    return list.sort((a, b) => {
      const left = this.sortValue(a, state.key);
      const right = this.sortValue(b, state.key);
      if (left < right) return -1 * direction;
      if (left > right) return 1 * direction;
      return 0;
    });
  });

  pagedDevices = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedDevices().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredDevices();
      this.page.set(1);
    });
  }

  private sortValue(device: BiometricDevice, key: string): string | number {
    switch (key) {
      case 'label':
        return device.label.toLowerCase();
      case 'branch':
        return this.branchName(device.branchId).toLowerCase();
      case 'syncMode':
        return device.syncMode;
      case 'status':
        return this.statusLabel(device);
      case 'lastSynced':
        return device.lastSyncedAt ?? '';
      case 'punches':
        return device.punchCountToday;
      default:
        return '';
    }
  }

  onSort(state: SortState): void {
    this.sort.set(state);
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [devices, branches] = await Promise.all([this.deviceService.getAll(), this.branchService.getAll()]);
      this.devices.set(devices);
      this.branches.set(branches);
    } finally {
      this.loading.set(false);
    }
  }

  addProvider(provider: BiometricDeviceProvider): void {
    this.addingDevice.set(false);
    this.router.navigate(['/organisation/biometric-devices/new'], { queryParams: { provider } });
  }

  providerLabel(provider: BiometricDeviceProvider): string {
    return this.providers.find((p) => p.value === provider)?.label ?? provider;
  }

  branchName(branchId: string | null): string {
    if (!branchId) return 'All branches';
    return this.branches().find((b) => b.id === branchId)?.name ?? 'Unknown branch';
  }

  async toggleEnabled(device: BiometricDevice): Promise<void> {
    this.togglingId.set(device.id);
    try {
      if (device.isEnabled) await this.deviceService.disable(device.id);
      else await this.deviceService.enable(device.id);
      this.devices.update((list) => list.map((d) => (d.id === device.id ? { ...d, isEnabled: !d.isEnabled } : d)));
      this.toast.success(device.isEnabled ? 'Device disabled.' : 'Device enabled.');
    } catch {
      this.toast.error('Could not update this device.');
    } finally {
      this.togglingId.set(null);
    }
  }

  async regenerateToken(device: BiometricDevice): Promise<void> {
    this.regeneratingId.set(device.id);
    try {
      const rawToken = await this.deviceService.regenerateToken(device.id);
      this.revealedToken.set({ deviceId: device.id, rawToken });
      this.toast.success('Token regenerated — the old token no longer works.');
    } catch {
      this.toast.error('Could not regenerate this device\'s token.');
    } finally {
      this.regeneratingId.set(null);
    }
  }

  dismissRevealedToken(): void {
    this.revealedToken.set(null);
  }

  async copyToken(rawToken: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(rawToken);
      this.toast.success('Token copied.');
    } catch {
      this.toast.error('Could not copy — select and copy the token manually.');
    }
  }

  statusTone(device: BiometricDevice): BadgeTone {
    if (!device.isEnabled) return 'neutral';
    if (device.isStale) return 'warning';
    return 'success';
  }

  statusLabel(device: BiometricDevice): string {
    if (!device.isEnabled) return 'Disabled';
    if (device.isStale) return 'Stale';
    return 'Active';
  }

  // Calls the real backend sync path (same PullSyncService the background worker
  // uses) rather than a hardcoded frontend message — whatever it reports back
  // (today: "not implemented yet" from the not-connected stub client) is the
  // truth, so a future real vendor adapter needs zero changes here.
  async syncNow(device: BiometricDevice): Promise<void> {
    this.syncingId.set(device.id);
    try {
      const result = await this.deviceService.syncNow(device.id);
      if (result.connected) {
        this.toast.success(`Synced — ${result.punchesRecorded} punch(es) recorded.`);
        await this.refresh();
      } else {
        this.toast.error(result.message ?? 'Could not sync this device.');
      }
    } catch {
      this.toast.error('Could not sync this device.');
    } finally {
      this.syncingId.set(null);
    }
  }
}
