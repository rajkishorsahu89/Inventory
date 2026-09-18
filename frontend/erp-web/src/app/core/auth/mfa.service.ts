import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface MfaStatus {
  enabled: boolean;
  requiredByOrganisation: boolean;
}

export interface MfaEnrollment {
  secret: string;
  otpAuthUri: string;
}

export interface MfaBackupCodes {
  backupCodes: string[];
}

@Injectable({ providedIn: 'root' })
export class MfaService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/me/mfa`;

  getStatus(): Promise<MfaStatus> {
    return firstValueFrom(this.http.get<MfaStatus>(this.baseUrl));
  }

  enroll(): Promise<MfaEnrollment> {
    return firstValueFrom(this.http.post<MfaEnrollment>(`${this.baseUrl}/enroll`, {}));
  }

  // Returns the one-time backup codes — the only moment they're ever visible.
  confirm(code: string): Promise<MfaBackupCodes> {
    return firstValueFrom(this.http.post<MfaBackupCodes>(`${this.baseUrl}/confirm`, { code }));
  }

  disable(password: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/disable`, { password }));
  }

  regenerateBackupCodes(password: string): Promise<MfaBackupCodes> {
    return firstValueFrom(this.http.post<MfaBackupCodes>(`${this.baseUrl}/backup-codes/regenerate`, { password }));
  }
}
