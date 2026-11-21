import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface CalibrationEntry {
  employeeId: string;
  employeeName: string;
  originalRating: number;
  calibratedRating: number;
  notes: string | null;
}

export interface CalibrationSessionSummary {
  id: string;
  title: string;
  periodStart: string;
  periodEnd: string;
  status: 'Open' | 'Closed';
  entryCount: number;
  createdAt: string;
}

export interface CalibrationSessionDetail {
  id: string;
  title: string;
  periodStart: string;
  periodEnd: string;
  status: 'Open' | 'Closed';
  createdAt: string;
  closedAt: string | null;
  entries: CalibrationEntry[];
}

@Injectable({ providedIn: 'root' })
export class CalibrationService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/hr/calibration`;

  getAll(): Promise<CalibrationSessionSummary[]> {
    return firstValueFrom(this.http.get<CalibrationSessionSummary[]>(this.base));
  }

  getById(id: string): Promise<CalibrationSessionDetail> {
    return firstValueFrom(this.http.get<CalibrationSessionDetail>(`${this.base}/${id}`));
  }

  create(title: string, periodStart: string, periodEnd: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.base, { title, periodStart, periodEnd }));
  }

  saveEntries(id: string, entries: { employeeId: string; originalRating: number; calibratedRating: number; notes: string | null }[]): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/${id}/entries`, { entries }));
  }

  close(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/${id}/close`, {}));
  }
}
