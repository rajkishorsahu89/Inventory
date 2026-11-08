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
  employeeCode: string;
  firstName: string;
  lastName: string;
  email: string;
  dateOfJoining: string;
  status: string;
  departmentName: string | null;
  designationName: string | null;
  branchName: string | null;
}

export interface TeamMemberGoal {
  id: string;
  title: string;
  description: string | null;
  dueDate: string | null;
  status: string;
  progressPercent: number;
}

export interface TeamMemberReview {
  id: string;
  periodStart: string;
  periodEnd: string;
  status: string;
  overallRating: number | null;
  managerComments: string | null;
  submittedAt: string | null;
}

export interface TeamMemberDetail {
  profile: DirectReport;
  recentLeave: TeamLeaveRequest[];
  recentAttendance: TeamAttendanceRecord[];
  goals: TeamMemberGoal[];
  reviews: TeamMemberReview[];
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
  lateByMinutes: number | null;
}

@Injectable({ providedIn: 'root' })
export class MyTeamService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/team`;

  getDirectReports(): Promise<DirectReport[]> {
    return firstValueFrom(this.http.get<DirectReport[]>(`${this.baseUrl}/direct-reports`));
  }

  getDirectReportDetail(id: string): Promise<TeamMemberDetail> {
    return firstValueFrom(this.http.get<TeamMemberDetail>(`${this.baseUrl}/direct-reports/${id}`));
  }

  getAllTeamLeave(): Promise<TeamLeaveRequest[]> {
    return firstValueFrom(this.http.get<TeamLeaveRequest[]>(`${this.baseUrl}/leave`));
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
