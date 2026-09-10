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
  managerId: string | null;
}

export interface CreateEmployeeRequest {
  firstName: string;
  lastName: string;
  email: string;
  dateOfJoining: string;
  departmentId: string | null;
  designationId: string | null;
  managerId: string | null;
}

export interface UpdateEmployeeRequest {
  firstName: string;
  lastName: string;
  email: string;
  dateOfJoining: string;
  departmentId: string | null;
  designationId: string | null;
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
}
