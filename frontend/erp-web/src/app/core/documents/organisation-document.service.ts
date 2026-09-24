import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface OrganisationDocument {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  category: string;
  uploadedByUserId: string;
  uploadedAt: string;
  rootDocumentId: string;
  versionNumber: number;
}

@Injectable({ providedIn: 'root' })
export class OrganisationDocumentService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation/documents`;

  getAll(): Promise<OrganisationDocument[]> {
    return firstValueFrom(this.http.get<OrganisationDocument[]>(this.baseUrl));
  }

  getVersions(rootDocumentId: string): Promise<OrganisationDocument[]> {
    return firstValueFrom(this.http.get<OrganisationDocument[]>(`${this.baseUrl}/${rootDocumentId}/versions`));
  }

  // previousVersionId: pass the document being replaced so this upload becomes
  // its next version instead of a brand-new, unrelated document.
  upload(file: File, category: string, previousVersionId?: string): Promise<string> {
    const form = new FormData();
    form.append('file', file);
    form.append('category', category);
    if (previousVersionId) form.append('previousVersionId', previousVersionId);
    return firstValueFrom(this.http.post<string>(this.baseUrl, form));
  }

  async download(document: OrganisationDocument): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/${document.id}/download`, { responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = document.fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
