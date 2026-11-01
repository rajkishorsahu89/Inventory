import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface ShiftRotaEntry {
  id: string;
  employeeId: string;
  employeeName: string;
  shiftId: string;
  shiftName: string;
  shiftStartTime: string;
  shiftEndTime: string;
  date: string;
}

@Injectable({ providedIn: 'root' })
export class ShiftRotaService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/shift-rota`;

  getByDateRange(from: string, to: string): Promise<ShiftRotaEntry[]> {
    return firstValueFrom(this.http.get<ShiftRotaEntry[]>(this.baseUrl, {
      params: { from, to },
    }));
  }

  upsert(employeeId: string, shiftId: string, date: string): Promise<string> {
    return firstValueFrom(this.http.put<string>(this.baseUrl, { employeeId, shiftId, date }));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
