import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface PublicJobPosting {
  id: string;
  title: string;
  departmentName: string | null;
  employmentType: string;
  positionsCount: number;
  openedAt: string;
}

export interface PublicJobPostingDetail extends PublicJobPosting {
  description: string | null;
}

export interface CareersPage {
  organisationName: string;
  postings: PublicJobPosting[];
}

export interface ApplyRequest {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  resume: File;
}

@Injectable({ providedIn: 'root' })
export class CareersService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/public/careers`;

  getCareersPage(organisationId: string): Promise<CareersPage> {
    return firstValueFrom(this.http.get<CareersPage>(`${this.baseUrl}/${organisationId}`));
  }

  getPosting(organisationId: string, jobPostingId: string): Promise<{ organisationName: string; posting: PublicJobPostingDetail }> {
    return firstValueFrom(
      this.http.get<{ organisationName: string; posting: PublicJobPostingDetail }>(
        `${this.baseUrl}/${organisationId}/postings/${jobPostingId}`
      )
    );
  }

  apply(organisationId: string, jobPostingId: string, request: ApplyRequest): Promise<{ message: string }> {
    const form = new FormData();
    form.append('firstName', request.firstName);
    form.append('lastName', request.lastName);
    form.append('email', request.email);
    if (request.phone) form.append('phone', request.phone);
    form.append('resume', request.resume);
    return firstValueFrom(this.http.post<{ message: string }>(`${this.baseUrl}/${organisationId}/postings/${jobPostingId}/apply`, form));
  }
}
