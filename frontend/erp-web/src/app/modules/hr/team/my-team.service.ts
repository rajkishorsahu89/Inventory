import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';
import { Goal, Review } from '../../ess/ess.service';
import { RequestSalaryRevisionRequest, SalaryRevisionRequest } from '../../payroll/salary-structures/salary-structure.service';

export interface CreateReviewRequest {
  employeeId: string;
  periodStart: string;
  periodEnd: string;
}

export interface SubmitReviewRequest {
  overallRating: number;
  managerComments: string;
}

export interface DirectReport {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  status: string;
  departmentName: string | null;
  designationName: string | null;
}

export interface TeamLeaveRequest {
  id: string;
  employeeId: string;
  employeeName: string;
  leaveType: string;
  startDate: string;
  endDate: string;
  reason: string;
  status: string;
  requestedAt: string;
}

export interface TeamAttendanceRecord {
  id: string;
  employeeId: string;
  employeeName: string;
  date: string;
  checkInAt: string;
  checkOutAt: string | null;
  source: string;
}

@Injectable({ providedIn: 'root' })
export class MyTeamService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/team`;

  getDirectReports(): Promise<DirectReport[]> {
    return firstValueFrom(this.http.get<DirectReport[]>(`${this.baseUrl}/direct-reports`));
  }

  getPendingLeave(): Promise<TeamLeaveRequest[]> {
    return firstValueFrom(this.http.get<TeamLeaveRequest[]>(`${this.baseUrl}/leave/pending`));
  }

  approveLeave(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/leave/${id}/approve`, {}));
  }

  rejectLeave(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/leave/${id}/reject`, {}));
  }

  getAttendance(date: string): Promise<TeamAttendanceRecord[]> {
    return firstValueFrom(this.http.get<TeamAttendanceRecord[]>(`${this.baseUrl}/attendance?date=${date}`));
  }

  getTeamGoals(): Promise<Goal[]> {
    return firstValueFrom(this.http.get<Goal[]>(`${this.baseUrl}/goals`));
  }

  getTeamReviews(): Promise<Review[]> {
    return firstValueFrom(this.http.get<Review[]>(`${this.baseUrl}/reviews`));
  }

  createReview(request: CreateReviewRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/reviews`, request));
  }

  submitReview(id: string, request: SubmitReviewRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/reviews/${id}/submit`, request));
  }

  getMySalaryRevisions(): Promise<SalaryRevisionRequest[]> {
    return firstValueFrom(this.http.get<SalaryRevisionRequest[]>(`${this.baseUrl}/salary-revisions`));
  }

  requestSalaryRevision(request: RequestSalaryRevisionRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/salary-revisions`, request));
  }
}
