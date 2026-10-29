import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export type SearchResultType = 'Employee' | 'Lead' | 'Contact' | 'Opportunity' | 'Contract' | 'WorkOrder' | 'MaintenanceSchedule';

export interface SearchResult {
  type: SearchResultType;
  id: string;
  title: string;
  subtitle: string;
}

@Injectable({ providedIn: 'root' })
export class SearchService {
  private readonly http = inject(HttpClient);

  search(query: string): Promise<SearchResult[]> {
    return firstValueFrom(this.http.get<SearchResult[]>(`${API_BASE_URL}/api/search`, { params: { q: query } }));
  }
}
