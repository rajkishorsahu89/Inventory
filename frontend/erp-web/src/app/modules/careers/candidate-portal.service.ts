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
}
