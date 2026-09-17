import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type BiometricDeviceProvider =
  | 'ZkTeco' | 'ESsl' | 'Suprema' | 'MatrixCosec' | 'RealtimeBiometrics'
  | 'MantraSoftech' | 'Hikvision' | 'Honeywell' | 'Anviz' | 'Virdi';

export type BiometricDeviceSyncMode = 'Push' | 'ScheduledPull';

export interface BiometricDevice {
  id: string;
  label: string;
  branchId: string | null;
  provider: BiometricDeviceProvider;
  syncMode: BiometricDeviceSyncMode;
  isEnabled: boolean;
  lastSyncedAt: string | null;
  punchCountToday: number;
  isStale: boolean;
  hasVendorApiCredential: boolean;
}

export interface RegisterDeviceRequest {
  label: string;
  branchId: string | null;
  provider: BiometricDeviceProvider;
  syncMode: BiometricDeviceSyncMode;
  vendorApiCredential: string | null;
}

export interface RegisterDeviceResult {
  id: string;
  rawToken: string;
}

export interface UpdateDeviceRequest {
  label: string;
  branchId: string | null;
  syncMode: BiometricDeviceSyncMode;
}

export interface EmployeeDeviceMapping {
  id: string;
  employeeId: string;
  deviceUserId: string;
}

export interface UnmappedPunchSummary {
  deviceUserId: string;
  count: number;
  lastSeenAt: string;
}

export interface PullSyncResult {
  connected: boolean;
  punchesRecorded: number;
  message: string | null;
}

@Injectable({ providedIn: 'root' })
export class BiometricDeviceService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/biometric-devices`;

  getAll(): Promise<BiometricDevice[]> {
    return firstValueFrom(this.http.get<BiometricDevice[]>(this.baseUrl));
  }

  register(request: RegisterDeviceRequest): Promise<RegisterDeviceResult> {
    return firstValueFrom(this.http.post<RegisterDeviceResult>(this.baseUrl, request));
  }

  update(id: string, request: UpdateDeviceRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  enable(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/enable`, {}));
  }

  disable(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/disable`, {}));
  }

  regenerateToken(id: string): Promise<string> {
    return firstValueFrom(this.http.post<{ rawToken: string }>(`${this.baseUrl}/${id}/regenerate-token`, {}))
      .then((r) => r.rawToken);
  }

  setVendorCredential(id: string, vendorApiCredential: string | null): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}/vendor-credential`, { vendorApiCredential }));
  }

  syncNow(id: string): Promise<PullSyncResult> {
    return firstValueFrom(this.http.post<PullSyncResult>(`${this.baseUrl}/${id}/sync-now`, {}));
  }

  getMappings(deviceId: string): Promise<EmployeeDeviceMapping[]> {
    return firstValueFrom(this.http.get<EmployeeDeviceMapping[]>(`${this.baseUrl}/${deviceId}/mappings`));
  }

  addMapping(deviceId: string, employeeId: string, deviceUserId: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${deviceId}/mappings`, { employeeId, deviceUserId }));
  }

  removeMapping(deviceId: string, mappingId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${deviceId}/mappings/${mappingId}`));
  }

  getUnmappedPunches(deviceId: string): Promise<UnmappedPunchSummary[]> {
    return firstValueFrom(this.http.get<UnmappedPunchSummary[]>(`${this.baseUrl}/${deviceId}/unmapped-punches`));
  }
}
