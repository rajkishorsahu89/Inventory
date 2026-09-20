import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Skill {
  id: string;
  name: string;
  category: string | null;
}

export interface CreateSkillRequest {
  name: string;
  category: string | null;
}

export interface EmployeeSkill {
  id: string;
  employeeId: string;
  skillId: string;
  skillName: string;
  skillCategory: string | null;
  proficiency: string;
  assignedOn: string;
}

export interface Certification {
  id: string;
  employeeId: string;
  name: string;
  issuingOrganization: string | null;
  issuedOn: string;
  expiresOn: string | null;
}

export interface AddCertificationRequest {
  name: string;
  issuingOrganization: string | null;
  issuedOn: string;
  expiresOn: string | null;
}

export interface ExpiringCertification {
  id: string;
  employeeId: string;
  employeeName: string;
  name: string;
  issuingOrganization: string | null;
  expiresOn: string;
}

@Injectable({ providedIn: 'root' })
export class SkillService {
  private readonly http = inject(HttpClient);
  private readonly skillsUrl = `${API_BASE_URL}/api/hr/skills`;
  private readonly certificationsUrl = `${API_BASE_URL}/api/hr/certifications`;

  getAll(): Promise<Skill[]> {
    return firstValueFrom(this.http.get<Skill[]>(this.skillsUrl));
  }

  create(request: CreateSkillRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.skillsUrl, request));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.skillsUrl}/${id}`));
  }

  getExpiringCertifications(withinDays = 60): Promise<ExpiringCertification[]> {
    return firstValueFrom(
      this.http.get<ExpiringCertification[]>(`${this.certificationsUrl}/expiring`, { params: { withinDays } }),
    );
  }
}
