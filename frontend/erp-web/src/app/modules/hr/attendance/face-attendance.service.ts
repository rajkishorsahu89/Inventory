import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

export interface EnrolledFace {
  employeeId: string;
  employeeName: string;
  employeeCode: string | null;
  photoKey: string | null;
  enrolledAt: string;
}

export interface VerifyResult {
  matched: boolean;
  checkedOut?: boolean;
  employeeId?: string;
  employeeName?: string;
  action?: string;
  distance?: number;
  message?: string;
  checkedInAt?: string;
}

@Injectable({ providedIn: 'root' })
export class FaceAttendanceService {
  private readonly http = inject(HttpClient);

  getEnrolled(): Promise<EnrolledFace[]> {
    return firstValueFrom(this.http.get<EnrolledFace[]>('/api/hr/face-attendance/enrolled'));
  }

  enroll(employeeId: string, descriptor: number[]): Promise<{ enrolled: boolean }> {
    return firstValueFrom(
      this.http.post<{ enrolled: boolean }>('/api/hr/face-attendance/enroll', { employeeId, descriptor })
    );
  }

  deleteEnrollment(employeeId: string): Promise<void> {
    return firstValueFrom(
      this.http.delete<void>(`/api/hr/face-attendance/enroll/${employeeId}`)
    );
  }

  verify(descriptor: number[], source = 'face-kiosk', latitude?: number | null, longitude?: number | null, preview = false): Promise<VerifyResult> {
    return firstValueFrom(
      this.http.post<VerifyResult>('/api/hr/face-attendance/verify', { descriptor, source, latitude: latitude ?? null, longitude: longitude ?? null, preview })
    );
  }
}
