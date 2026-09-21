import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Contact {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string | null;
  companyName: string;
  leadId: string | null;
  createdAt: string;
  isActive: boolean;
}

export interface CreateContactRequest {
  firstName: string;
  lastName: string;
  email: string;
  phone: string | null;
  companyName: string;
}

@Injectable({ providedIn: 'root' })
export class ContactService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/crm/contacts`;

  getAll(): Promise<Contact[]> {
    return firstValueFrom(this.http.get<Contact[]>(this.baseUrl));
  }

  create(request: CreateContactRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: CreateContactRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  deactivate(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/deactivate`, {}));
  }

  activate(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/activate`, {}));
  }
}
