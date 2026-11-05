import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Offer {
  id: string;
  jobApplicationId: string;
  offeredCtc: number;
  proposedStartDate: string | null;
  notes: string | null;
  status: string;
  extendedAt: string;
  respondedAt: string | null;
  declineReason: string | null;
  offerLetterFileName: string | null;
  basicMonthly: number | null;
  hraMonthly: number | null;
  specialAllowanceMonthly: number | null;
  ltaMonthly: number | null;
  mobileMonthly: number | null;
  petrolMonthly: number | null;
  driverMonthly: number | null;
  professionalImprovementMonthly: number | null;
  internetMonthly: number | null;
}

export interface ExtendOfferRequest {
  jobApplicationId: string;
  offeredCtc: number;
  proposedStartDate: string | null;
  notes: string | null;
  basicMonthly?: number | null;
  hraMonthly?: number | null;
  specialAllowanceMonthly?: number | null;
  ltaMonthly?: number | null;
  mobileMonthly?: number | null;
  petrolMonthly?: number | null;
  driverMonthly?: number | null;
  professionalImprovementMonthly?: number | null;
  internetMonthly?: number | null;
}

@Injectable({ providedIn: 'root' })
export class OfferService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/offers`;

  async getForApplication(jobApplicationId: string): Promise<Offer | null> {
    try {
      return await firstValueFrom(this.http.get<Offer>(`${this.baseUrl}/application/${jobApplicationId}`));
    } catch {
      return null;
    }
  }

  extend(request: ExtendOfferRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  uploadLetter(offerId: string, file: File): Promise<void> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${offerId}/letter`, form));
  }

  async downloadLetter(jobApplicationId: string, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/application/${jobApplicationId}/letter`, { responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }
}
