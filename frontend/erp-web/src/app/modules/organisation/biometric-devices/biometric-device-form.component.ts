import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../../hr/branches/branch.service';
import { PROVIDERS } from './biometric-devices.component';
import { BiometricDeviceProvider, BiometricDeviceService, BiometricDeviceSyncMode } from './biometric-device.service';

const SYNC_MODE_OPTIONS: SelectOption[] = [
  { value: 'Push', label: 'Push — the device calls us' },
  { value: 'ScheduledPull', label: 'Scheduled pull (not yet available for any vendor)' },
];

@Component({
  selector: 'app-biometric-device-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './biometric-device-form.component.html',
})
export class BiometricDeviceFormComponent implements OnInit {
  private readonly deviceService = inject(BiometricDeviceService);
  private readonly branchService = inject(BranchService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly breadcrumbs = [{ label: 'Biometric Devices', routerLink: '/organisation/biometric-devices' }, { label: 'Add Device' }];
  readonly syncModeOptions = SYNC_MODE_OPTIONS;

  deviceId: string | null = null;
  loading = signal(true);
  saving = signal(false);
  error = signal('');
  branches = signal<Branch[]>([]);
  registeredToken = signal<string | null>(null);

  branchOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'All branches (optional)' },
    ...this.branches().map((b) => ({ value: b.id, label: b.name })),
  ]);

  form: { label: string; branchId: string; provider: BiometricDeviceProvider; syncMode: BiometricDeviceSyncMode } = {
    label: '',
    branchId: '',
    provider: 'ZkTeco',
    syncMode: 'Push',
  };

  providerLabel(): string {
    return PROVIDERS.find((p) => p.value === this.form.provider)?.label ?? this.form.provider;
  }

  async ngOnInit(): Promise<void> {
    this.deviceId = this.route.snapshot.paramMap.get('id');
    this.branches.set(await this.branchService.getAll());

    if (this.deviceId) {
      const devices = await this.deviceService.getAll();
      const device = devices.find((d) => d.id === this.deviceId);
      if (device) {
        this.form = { label: device.label, branchId: device.branchId ?? '', provider: device.provider, syncMode: device.syncMode };
      }
    } else {
      const providerParam = this.route.snapshot.queryParamMap.get('provider') as BiometricDeviceProvider | null;
      if (providerParam) this.form.provider = providerParam;
    }

    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      if (this.deviceId) {
        await this.deviceService.update(this.deviceId, {
          label: this.form.label.trim(),
          branchId: this.form.branchId || null,
          syncMode: this.form.syncMode,
        });
        this.toast.success('Device updated.');
        await this.router.navigate(['/organisation/biometric-devices']);
      } else {
        const result = await this.deviceService.register({
          label: this.form.label.trim(),
          branchId: this.form.branchId || null,
          provider: this.form.provider,
          syncMode: this.form.syncMode,
        });
        this.registeredToken.set(result.rawToken);
      }
    } catch {
      this.error.set('Could not save this device — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  async copyToken(): Promise<void> {
    const token = this.registeredToken();
    if (!token) return;
    try {
      await navigator.clipboard.writeText(token);
      this.toast.success('Token copied.');
    } catch {
      this.toast.error('Could not copy — select and copy the token manually.');
    }
  }

  done(): void {
    this.router.navigate(['/organisation/biometric-devices']);
  }

  cancel(): void {
    this.router.navigate(['/organisation/biometric-devices']);
  }
}
