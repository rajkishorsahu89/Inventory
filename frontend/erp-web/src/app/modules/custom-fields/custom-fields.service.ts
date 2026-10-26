import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface CustomFieldDefinition {
  id: string; entityType: string; fieldName: string; label: string;
  fieldType: string; options: string | null; isRequired: boolean;
  displayOrder: number; isActive: boolean; createdAt: string;
}
export interface CustomFieldValue {
  id: string; entityId: string; definitionId: string;
  fieldName: string; label: string; fieldType: string;
  value: string | null; createdAt: string; updatedAt: string;
}
export interface CreateDefinitionRequest {
  entityType: string; fieldName: string; label: string;
  fieldType: string; options: string | null; isRequired: boolean; displayOrder: number;
}
export interface UpdateDefinitionRequest {
  label: string; fieldType: string; options: string | null; isRequired: boolean; displayOrder: number;
}

@Injectable({ providedIn: 'root' })
export class CustomFieldsService {
  private http = inject(HttpClient);
  private base = API_BASE_URL;

  getDefinitions(entityType?: string) {
    const qs = entityType ? `?entityType=${entityType}` : '';
    return firstValueFrom(this.http.get<CustomFieldDefinition[]>(`${this.base}/api/custom-fields/definitions${qs}`));
  }
  createDefinition(r: CreateDefinitionRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/custom-fields/definitions`, r)); }
  updateDefinition(id: string, r: UpdateDefinitionRequest) { return firstValueFrom(this.http.put(`${this.base}/api/custom-fields/definitions/${id}`, r)); }
  toggleDefinition(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/custom-fields/definitions/${id}/toggle`, {})); }
  deleteDefinition(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/custom-fields/definitions/${id}`)); }
  getValues(entityType: string, entityId: string) {
    return firstValueFrom(this.http.get<CustomFieldValue[]>(`${this.base}/api/custom-fields/values/${entityType}/${entityId}`));
  }
  upsertValue(entityType: string, entityId: string, definitionId: string, value: string | null) {
    return firstValueFrom(this.http.post(`${this.base}/api/custom-fields/values/${entityType}/${entityId}`, { definitionId, value }));
  }
}
