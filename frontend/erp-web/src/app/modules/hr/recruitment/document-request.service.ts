import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface CandidateDocumentRequest {
  id: string;
  candidateId: string;
  title: string;
  description: string | null;
  requestedAt: string;
  originalFileName: string | null;
  uploadedAt: string | null;
}

function detectMimeType(fileName: string): string {
  const ext = (fileName.split('.').pop() ?? '').toLowerCase();
  const map: Record<string, string> = {
    pdf: 'application/pdf',
    jpg: 'image/jpeg', jpeg: 'image/jpeg',
    png: 'image/png', gif: 'image/gif', webp: 'image/webp', bmp: 'image/bmp',
    doc: 'application/msword',
    docx: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
  };
  return map[ext] ?? 'application/octet-stream';
}

export function isPreviewable(fileName: string | null): boolean {
  if (!fileName) return false;
  const ext = (fileName.split('.').pop() ?? '').toLowerCase();
  return ['pdf', 'jpg', 'jpeg', 'png', 'gif', 'webp', 'bmp'].includes(ext);
}

export function isImageFile(fileName: string | null): boolean {
  if (!fileName) return false;
  const ext = (fileName.split('.').pop() ?? '').toLowerCase();
  return ['jpg', 'jpeg', 'png', 'gif', 'webp', 'bmp'].includes(ext);
}

@Injectable({ providedIn: 'root' })
export class DocumentRequestService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/candidates`;

  createDocumentRequest(candidateId: string, title: string, description: string | null): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${candidateId}/document-requests`, { title, description }));
  }

  getDocumentRequests(candidateId: string): Promise<CandidateDocumentRequest[]> {
    return firstValueFrom(this.http.get<CandidateDocumentRequest[]>(`${this.baseUrl}/${candidateId}/document-requests`));
  }

  removeUpload(candidateId: string, requestId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${candidateId}/document-requests/${requestId}/file`));
  }

  async getDocumentBlobUrl(candidateId: string, requestId: string, fileName: string): Promise<string> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/${candidateId}/document-requests/${requestId}/download`, { responseType: 'blob' }),
    );
    return URL.createObjectURL(new Blob([blob], { type: detectMimeType(fileName) }));
  }

  async downloadDocument(candidateId: string, requestId: string, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/${candidateId}/document-requests/${requestId}/download`, { responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }
}
