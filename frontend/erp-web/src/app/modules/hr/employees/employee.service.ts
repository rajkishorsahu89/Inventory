import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Employee {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  dateOfJoining: string;
  status: string;
  departmentId: string | null;
  departmentName: string | null;
  designationId: string | null;
  designationName: string | null;
  branchId: string | null;
  branchName: string | null;
  managerId: string | null;
  dateOfBirth: string | null;
  gender: string | null;
  maritalStatus: string | null;
  bloodGroup: string | null;
  personalPhone: string | null;
  personalEmail: string | null;
  address: string | null;
  emergencyContactName: string | null;
  emergencyContactRelationship: string | null;
  emergencyContactPhone: string | null;
  nationalId: string | null;
  taxId: string | null;
}

export interface UpdatePersonalDetailsRequest {
  dateOfBirth: string | null;
  gender: string | null;
  maritalStatus: string | null;
  bloodGroup: string | null;
  personalPhone: string | null;
  personalEmail: string | null;
  address: string | null;
  emergencyContactName: string | null;
  emergencyContactRelationship: string | null;
  emergencyContactPhone: string | null;
  nationalId: string | null;
  taxId: string | null;
}

export interface EmployeeJobHistoryEntry {
  id: string;
  effectiveDate: string;
  departmentId: string | null;
  departmentName: string | null;
  designationId: string | null;
  designationName: string | null;
  branchId: string | null;
  branchName: string | null;
  managerId: string | null;
  managerName: string | null;
  changeReason: string;
}

export interface PriorEmploymentEntry {
  id: string;
  companyName: string;
  jobTitle: string;
  startDate: string;
  endDate: string | null;
}

export interface AddPriorEmploymentRequest {
  companyName: string;
  jobTitle: string;
  startDate: string;
  endDate: string | null;
}

export interface CreateEmployeeRequest {
  firstName: string;
  lastName: string;
  email: string;
  dateOfJoining: string;
  departmentId: string | null;
  designationId: string | null;
  branchId: string | null;
  managerId: string | null;
}

export interface UpdateEmployeeRequest {
  firstName: string;
  lastName: string;
  email: string;
  dateOfJoining: string;
  departmentId: string | null;
  designationId: string | null;
  branchId: string | null;
  managerId: string | null;
}

@Injectable({ providedIn: 'root' })
export class EmployeeService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/employees`;

  getAll(): Promise<Employee[]> {
    return firstValueFrom(this.http.get<Employee[]>(this.baseUrl));
  }

  getById(id: string): Promise<Employee> {
    return firstValueFrom(this.http.get<Employee>(`${this.baseUrl}/${id}`));
  }

  create(request: CreateEmployeeRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: UpdateEmployeeRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  offboard(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/offboard`, {}));
  }

  linkUser(employeeId: string, userId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${employeeId}/link-user`, { userId }));
  }

  updatePersonalDetails(id: string, request: UpdatePersonalDetailsRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}/personal-details`, request));
  }

  getJobHistory(id: string): Promise<EmployeeJobHistoryEntry[]> {
    return firstValueFrom(this.http.get<EmployeeJobHistoryEntry[]>(`${this.baseUrl}/${id}/job-history`));
  }

  getPriorEmployment(id: string): Promise<PriorEmploymentEntry[]> {
    return firstValueFrom(this.http.get<PriorEmploymentEntry[]>(`${this.baseUrl}/${id}/prior-employment`));
  }

  addPriorEmployment(id: string, request: AddPriorEmploymentRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/prior-employment`, request));
  }
}
