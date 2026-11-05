import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface CandidateProfile {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string | null;
  resumeFileName: string | null;
  createdAt: string;
}

export interface UpdateProfileRequest {
  firstName: string;
  lastName: string;
  phone: string | null;
}

export interface MyApplication {
  id: string;
  jobPostingTitle: string;
  stage: string;
  appliedAt: string;
}

export interface MyOffer {
  id: string;
  jobApplicationId: string;
  offeredCtc: number;
  proposedStartDate: string | null;
  notes: string | null;
  status: string;
  extendedAt: string;
  respondedAt: string | null;
  declineReason: string | null;
}

export interface MyInterview {
  id: string;
  roundLabel: string | null;
  interviewerName: string;
  scheduledAt: string;
  notes: string | null;
  candidateStatus: string;
}

export interface MyDocumentRequest {
  id: string;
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
export class CandidatePortalService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/candidate-portal`;

  getMe(): Promise<CandidateProfile> {
    return firstValueFrom(this.http.get<CandidateProfile>(`${this.baseUrl}/me`));
  }

  updateMe(request: UpdateProfileRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/me`, request));
  }

  getApplications(): Promise<MyApplication[]> {
    return firstValueFrom(this.http.get<MyApplication[]>(`${this.baseUrl}/applications`));
  }

  async getOffer(applicationId: string): Promise<MyOffer | null> {
    try {
      return await firstValueFrom(this.http.get<MyOffer>(`${this.baseUrl}/applications/${applicationId}/offer`));
    } catch {
      return null;
    }
  }

  acceptOffer(applicationId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/applications/${applicationId}/offer/accept`, {}));
  }

  declineOffer(applicationId: string, reason: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/applications/${applicationId}/offer/decline`, { reason }));
  }

  async downloadOfferLetter(applicationId: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/applications/${applicationId}/offer/letter`, { responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = 'Offer-Letter.pdf';
    link.click();
    URL.revokeObjectURL(url);
  }

  uploadResume(file: File): Promise<void> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/me/resume`, form));
  }

  async downloadResume(fileName: string): Promise<void> {
    const blob = await firstValueFrom(this.http.get(`${this.baseUrl}/me/resume`, { responseType: 'blob' }));
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  getMyInterviews(applicationId: string): Promise<MyInterview[]> {
    return firstValueFrom(this.http.get<MyInterview[]>(`${this.baseUrl}/applications/${applicationId}/interviews`));
  }

  acceptInterview(interviewId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/interviews/${interviewId}/accept`, {}));
  }

  declineInterview(interviewId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/interviews/${interviewId}/decline`, {}));
  }

  getMyDocumentRequests(): Promise<MyDocumentRequest[]> {
    return firstValueFrom(this.http.get<MyDocumentRequest[]>(`${this.baseUrl}/document-requests`));
  }

  uploadDocument(requestId: string, file: File): Promise<void> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/document-requests/${requestId}/upload`, form));
  }

  async getDocumentBlobUrl(requestId: string, fileName: string): Promise<string> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/document-requests/${requestId}/download`, { responseType: 'blob' }),
    );
    return URL.createObjectURL(new Blob([blob], { type: detectMimeType(fileName) }));
  }

  async downloadMyDocument(requestId: string, originalFileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/document-requests/${requestId}/download`, { responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = originalFileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  removeDocument(requestId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/document-requests/${requestId}/file`));
  }
}
