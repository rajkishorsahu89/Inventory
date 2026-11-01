import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Branch {
  id: string;
  name: string;
  latitude: number | null;
  longitude: number | null;
}

export interface CreateBranchRequest {
  name: string;
  latitude?: number | null;
  longitude?: number | null;
}

@Injectable({ providedIn: 'root' })
export class BranchService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/branches`;

  getAll(): Promise<Branch[]> {
    return firstValueFrom(this.http.get<Branch[]>(this.baseUrl));
  }

  create(request: CreateBranchRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, name: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, { name }));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
