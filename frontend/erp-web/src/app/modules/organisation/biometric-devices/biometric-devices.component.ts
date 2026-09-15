import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../../hr/branches/branch.service';
import { BiometricDevice, BiometricDeviceProvider, BiometricDeviceService } from './biometric-device.service';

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
  imports: [DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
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
  togglingId = signal<string | null>(null);
  regeneratingId = signal<string | null>(null);
  revealedToken = signal<{ deviceId: string; rawToken: string } | null>(null);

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

  // ScheduledPull is selectable as a sync mode (decision confirmed with the user:
  // push mode fully works for every provider, pull is config-only for now), so
  // this deliberately tells the truth rather than pretending to sync.
  syncNow(device: BiometricDevice): void {
    this.toast.error(`Pull-mode sync for ${this.providerLabel(device.provider)} isn't implemented yet.`);
  }
}
