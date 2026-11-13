import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { API_BASE_URL } from '../../../core/api/api.config';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../../hr/branches/branch.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { PROVIDERS } from './biometric-devices.component';
import {
  BiometricDevice,
  BiometricDeviceProvider,
  BiometricDeviceService,
  BiometricDeviceSyncMode,
  EmployeeDeviceMapping,
  UnmappedPunchSummary,
} from './biometric-device.service';

const SYNC_MODE_OPTIONS: SelectOption[] = [
  { value: 'Push', label: 'Push — the device calls us' },
  { value: 'ScheduledPull', label: 'Scheduled pull (not yet available for any vendor)' },
];

@Component({
  selector: 'app-biometric-device-form',
  standalone: true,
  imports: [DatePipe, FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './biometric-device-form.component.html',
})
export class BiometricDeviceFormComponent implements OnInit {
  private readonly deviceService = inject(BiometricDeviceService);
  private readonly branchService = inject(BranchService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly breadcrumbs = [{ label: 'Biometric Devices', routerLink: '/organisation/biometric-devices' }, { label: 'Add Device' }];
  readonly syncModeOptions = SYNC_MODE_OPTIONS;
  readonly pushEndpointUrl = `${API_BASE_URL}/api/hr/attendance/device-punch`;

  deviceId: string | null = null;
  loading = signal(true);
  saving = signal(false);
  error = signal('');
  branches = signal<Branch[]>([]);
  registeredToken = signal<string | null>(null);
  device = signal<BiometricDevice | null>(null);

  employees = signal<Employee[]>([]);
  mappings = signal<EmployeeDeviceMapping[]>([]);
  mappingForm = { employeeId: '', deviceUserId: '' };
  addingMapping = signal(false);
  removingMappingId = signal<string | null>(null);

  unmappedPunches = signal<UnmappedPunchSummary[]>([]);

  branchOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'All branches (optional)' },
    ...this.branches().map((b) => ({ value: b.id, label: b.name })),
  ]);

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees()
      .filter((e) => !this.mappings().some((m) => m.employeeId === e.id))
      .map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  form: { label: string; branchId: string; provider: BiometricDeviceProvider; syncMode: BiometricDeviceSyncMode; vendorApiCredential: string } = {
    label: '',
    branchId: '',
    provider: 'ZkTeco',
    syncMode: 'Push',
    vendorApiCredential: '',
  };

  vendorCredentialInput = '';
  savingVendorCredential = signal(false);

  providerLabel(): string {
    return PROVIDERS.find((p) => p.value === this.form.provider)?.label ?? this.form.provider;
  }

  async ngOnInit(): Promise<void> {
    this.deviceId = this.route.snapshot.paramMap.get('id');
    this.branches.set(await this.branchService.getAll());

    if (this.deviceId) {
      const [devices, employees, mappings, unmappedPunches] = await Promise.all([
        this.deviceService.getAll(),
        this.employeeService.getAll(),
        this.deviceService.getMappings(this.deviceId),
        this.deviceService.getUnmappedPunches(this.deviceId),
      ]);
      const device = devices.find((d) => d.id === this.deviceId);
      if (device) {
        this.form = {
          label: device.label,
          branchId: device.branchId ?? '',
          provider: device.provider,
          syncMode: device.syncMode,
          vendorApiCredential: '',
        };
        this.device.set(device);
      }
      this.employees.set(employees);
      this.mappings.set(mappings);
      this.unmappedPunches.set(unmappedPunches);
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
        this.device.update((d) => (d ? { ...d, label: this.form.label.trim(), branchId: this.form.branchId || null, syncMode: this.form.syncMode } : d));
        this.toast.success('Device updated.');
      } else {
        const result = await this.deviceService.register({
          label: this.form.label.trim(),
          branchId: this.form.branchId || null,
          provider: this.form.provider,
          syncMode: this.form.syncMode,
          vendorApiCredential: this.form.vendorApiCredential.trim() || null,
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

  async setVendorCredential(): Promise<void> {
    if (!this.deviceId || !this.vendorCredentialInput.trim()) return;

    this.savingVendorCredential.set(true);
    try {
      await this.deviceService.setVendorCredential(this.deviceId, this.vendorCredentialInput.trim());
      this.device.update((d) => (d ? { ...d, hasVendorApiCredential: true } : d));
      this.vendorCredentialInput = '';
      this.toast.success('Vendor API credential saved.');
    } catch {
      this.toast.error('Could not save this credential.');
    } finally {
      this.savingVendorCredential.set(false);
    }
  }

  async clearVendorCredential(): Promise<void> {
    if (!this.deviceId) return;

    this.savingVendorCredential.set(true);
    try {
      await this.deviceService.setVendorCredential(this.deviceId, null);
      this.device.update((d) => (d ? { ...d, hasVendorApiCredential: false } : d));
      this.toast.success('Vendor API credential removed.');
    } catch {
      this.toast.error('Could not remove this credential.');
    } finally {
      this.savingVendorCredential.set(false);
    }
  }

  done(): void {
    this.router.navigate(['/organisation/biometric-devices']);
  }

  cancel(): void {
    this.router.navigate(['/organisation/biometric-devices']);
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  async addMapping(): Promise<void> {
    if (!this.deviceId || !this.mappingForm.employeeId || !this.mappingForm.deviceUserId.trim()) return;

    this.addingMapping.set(true);
    try {
      const id = await this.deviceService.addMapping(this.deviceId, this.mappingForm.employeeId, this.mappingForm.deviceUserId.trim());
      this.mappings.update((list) => [
        ...list,
        { id, employeeId: this.mappingForm.employeeId, deviceUserId: this.mappingForm.deviceUserId.trim() },
      ]);
      this.mappingForm = { employeeId: '', deviceUserId: '' };
      this.toast.success('Employee mapped.');
      this.unmappedPunches.set(await this.deviceService.getUnmappedPunches(this.deviceId));
    } catch {
      this.toast.error('Could not map this employee — the device user ID may already be in use.');
    } finally {
      this.addingMapping.set(false);
    }
  }

  // Pre-fills the device user ID from a punch that's actually arrived — the admin
  // still picks who it belongs to, since a raw badge number like "U0001" doesn't
  // say that on its own.
  mapUnmapped(summary: UnmappedPunchSummary): void {
    this.mappingForm.deviceUserId = summary.deviceUserId;
  }

  async removeMapping(mapping: EmployeeDeviceMapping): Promise<void> {
    if (!this.deviceId) return;

    this.removingMappingId.set(mapping.id);
    try {
      await this.deviceService.removeMapping(this.deviceId, mapping.id);
      this.mappings.update((list) => list.filter((m) => m.id !== mapping.id));
      this.toast.success('Mapping removed.');
    } catch {
      this.toast.error('Could not remove this mapping.');
    } finally {
      this.removingMappingId.set(null);
    }
  }
}
