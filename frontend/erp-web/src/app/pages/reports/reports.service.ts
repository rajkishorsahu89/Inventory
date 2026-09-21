import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface AttendanceSummary {
  year: number;
  month: number;
  workingDaysElapsed: number;
  activeEmployeeCount: number;
  presentEmployeeDays: number;
  attendanceRatePercent: number;
}

@Injectable({ providedIn: 'root' })
export class ReportsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/attendance`;

  getAttendanceSummary(year: number, month: number): Promise<AttendanceSummary> {
    return firstValueFrom(this.http.get<AttendanceSummary>(`${this.baseUrl}/summary`, { params: { year, month } }));
  }

  async downloadLeaveLiabilityCsv(year: number, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${API_BASE_URL}/api/hr/reports/leave-liability`, { params: { year }, responseType: 'blob' })
    );
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }
}
