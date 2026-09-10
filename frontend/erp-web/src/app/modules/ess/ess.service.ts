import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';
import { Employee } from '../hr/employees/employee.service';

export interface AttendanceRecord {
  id: string;
  employeeId: string;
  date: string;
  checkInAt: string;
  checkOutAt: string | null;
  source: string;
}

export interface LeaveRequest {
  id: string;
  employeeId: string;
  leaveType: string;
  startDate: string;
  endDate: string;
  reason: string;
  status: string;
  requestedAt: string;
}

export interface RequestLeaveRequest {
  leaveType: string;
  startDate: string;
  endDate: string;
  reason: string;
}

export interface LeaveBalance {
  leaveType: string;
  entitlement: number;
  used: number;
  remaining: number;
}

export interface PayslipSummary {
  payrollRunId: string;
  payPeriodMonth: number;
  payPeriodYear: number;
  runDate: string;
  netPay: number;
}

export interface Payslip {
  payrollRunId: string;
  payPeriodMonth: number;
  payPeriodYear: number;
  runStatus: string;
  runDate: string;
  basic: number;
  hra: number;
  specialAllowance: number;
  grossPay: number;
  pfEmployeeContribution: number;
  pfEmployerContribution: number;
  pensionContribution: number;
  taxDeducted: number;
  netPay: number;
}

@Injectable({ providedIn: 'root' })
export class EssService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/ess/me`;

  getMyProfile(): Promise<Employee> {
    return firstValueFrom(this.http.get<Employee>(this.baseUrl));
  }

  getMyAttendance(): Promise<AttendanceRecord[]> {
    return firstValueFrom(this.http.get<AttendanceRecord[]>(`${this.baseUrl}/attendance`));
  }

  checkIn(): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/attendance/check-in`, { source: 'Web' }));
  }

  checkOut(): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/attendance/check-out`, {}));
  }

  getMyLeave(): Promise<LeaveRequest[]> {
    return firstValueFrom(this.http.get<LeaveRequest[]>(`${this.baseUrl}/leave`));
  }

  getMyLeaveBalance(): Promise<LeaveBalance[]> {
    return firstValueFrom(this.http.get<LeaveBalance[]>(`${this.baseUrl}/leave/balance`));
  }

  requestLeave(request: RequestLeaveRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/leave`, request));
  }

  cancelLeave(leaveRequestId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/leave/${leaveRequestId}/cancel`, {}));
  }

  getMyPayslips(): Promise<PayslipSummary[]> {
    return firstValueFrom(this.http.get<PayslipSummary[]>(`${this.baseUrl}/payslips`));
  }

  getMyPayslip(payrollRunId: string): Promise<Payslip> {
    return firstValueFrom(this.http.get<Payslip>(`${this.baseUrl}/payslips/${payrollRunId}`));
  }
}
