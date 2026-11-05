import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface JobPosting {
  id: string;
  title: string;
  departmentId: string | null;
  departmentName: string | null;
  designationId: string | null;
  designationName: string | null;
  description: string | null;
  employmentType: string;
  positionsCount: number;
  status: string;
  openedAt: string;
  closedAt: string | null;
  applicationCount: number;
}

export interface CreateJobPostingRequest {
  title: string;
  departmentId: string | null;
  designationId: string | null;
  description: string | null;
  employmentType: string;
  positionsCount: number;
}

export interface UpdateJobPostingRequest {
  title: string;
  departmentId: string | null;
  designationId: string | null;
  description: string | null;
  employmentType: string;
  positionsCount: number;
}

export interface CandidateApplication {
  jobPostingTitle: string;
  stage: string;
}

export interface Candidate {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string | null;
  resumeFileName: string | null;
  createdAt: string;
  applications: CandidateApplication[];
}

export interface CreateCandidateRequest {
  firstName: string;
  lastName: string;
  email: string;
  phone: string | null;
}

export interface UpdateCandidateRequest {
  firstName: string;
  lastName: string;
  phone: string | null;
}

export interface JobApplication {
  id: string;
  jobPostingId: string;
  jobPostingTitle: string;
  candidateId: string;
  candidateName: string;
  candidateEmail: string;
  stage: string;
  source: string;
  sourceDetail: string | null;
  notes: string | null;
  rejectedReason: string | null;
  hiredEmployeeId: string | null;
  appliedAt: string;
  stageUpdatedAt: string;
}

export interface HireRequest {
  dateOfJoining: string;
  branchId: string | null;
  managerId: string | null;
}

export interface ApplicationSourceSummary {
  source: string;
  totalApplications: number;
  hiredCount: number;
}

@Injectable({ providedIn: 'root' })
export class RecruitmentService {
  private readonly http = inject(HttpClient);
  private readonly postingsUrl = `${API_BASE_URL}/api/hr/job-postings`;
  private readonly candidatesUrl = `${API_BASE_URL}/api/hr/candidates`;
  private readonly applicationsUrl = `${API_BASE_URL}/api/hr/applications`;

  getJobPostings(): Promise<JobPosting[]> {
    return firstValueFrom(this.http.get<JobPosting[]>(this.postingsUrl));
  }

  getJobPosting(id: string): Promise<JobPosting> {
    return firstValueFrom(this.http.get<JobPosting>(`${this.postingsUrl}/${id}`));
  }

  createJobPosting(request: CreateJobPostingRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.postingsUrl, request));
  }

  updateJobPosting(id: string, request: UpdateJobPostingRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.postingsUrl}/${id}`, request));
  }

  closeJobPosting(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.postingsUrl}/${id}/close`, {}));
  }

  reopenJobPosting(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.postingsUrl}/${id}/reopen`, {}));
  }

  getApplications(jobPostingId: string): Promise<JobApplication[]> {
    return firstValueFrom(this.http.get<JobApplication[]>(`${this.postingsUrl}/${jobPostingId}/applications`));
  }

  addToPipeline(jobPostingId: string, candidateId: string, source: string | null, sourceDetail: string | null): Promise<string> {
    return firstValueFrom(
      this.http.post<string>(`${this.postingsUrl}/${jobPostingId}/applications`, { candidateId, source, sourceDetail }),
    );
  }

  getSourceSummary(): Promise<ApplicationSourceSummary[]> {
    return firstValueFrom(this.http.get<ApplicationSourceSummary[]>(`${this.applicationsUrl}/source-summary`));
  }

  getCandidates(): Promise<Candidate[]> {
    return firstValueFrom(this.http.get<Candidate[]>(this.candidatesUrl));
  }

  createCandidate(request: CreateCandidateRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.candidatesUrl, request));
  }

  updateCandidate(id: string, request: UpdateCandidateRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.candidatesUrl}/${id}`, request));
  }

  uploadResume(candidateId: string, file: File): Promise<void> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<void>(`${this.candidatesUrl}/${candidateId}/resume`, form));
  }

  async downloadResume(candidateId: string, fileName: string): Promise<void> {
    const blob = await firstValueFrom(this.http.get(`${this.candidatesUrl}/${candidateId}/resume`, { responseType: 'blob' }));
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  getApplicationsByCandidate(candidateId: string): Promise<JobApplication[]> {
    return firstValueFrom(this.http.get<JobApplication[]>(`${this.candidatesUrl}/${candidateId}/applications`));
  }

  advanceStage(applicationId: string, stage: string, notes: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.applicationsUrl}/${applicationId}/advance`, { stage, notes }));
  }

  rejectApplication(applicationId: string, reason: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.applicationsUrl}/${applicationId}/reject`, { reason }));
  }

  hireApplication(applicationId: string, request: HireRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.applicationsUrl}/${applicationId}/hire`, request));
  }
}
