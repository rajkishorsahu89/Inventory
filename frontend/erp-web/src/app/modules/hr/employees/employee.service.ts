import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';
import { Asset } from '../assets/asset.service';
import { EmployeeCase } from '../employee-cases/employee-case.service';
import { AddCertificationRequest, Certification, EmployeeSkill } from '../skills/skill.service';

export interface Employee {
  id: string;
  employeeCode: string;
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
  userId: string | null;
  probationEndDate: string | null;
  confirmedAt: string | null;
  shiftId: string | null;
  shiftName: string | null;
  shiftStartTime: string | null;
  shiftEndTime: string | null;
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
  pan: string | null;
  aadharNumber: string | null;
  passportNumber: string | null;
  drivingLicenseNumber: string | null;
  state: string | null;
  bankAccountNumber: string | null;
  bankIfscCode: string | null;
  bankAccountHolderName: string | null;
  hasPhoto: boolean;
  resignationDate: string | null;
  noticePeriodDays: number | null;
  lastWorkingDay: string | null;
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
  pan: string | null;
  aadharNumber: string | null;
  passportNumber: string | null;
  drivingLicenseNumber: string | null;
  state: string | null;
  bankAccountNumber: string | null;
  bankIfscCode: string | null;
  bankAccountHolderName: string | null;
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

export interface EmployeeDependent {
  id: string;
  name: string;
  relationship: string;
  dateOfBirth: string | null;
  gender: string | null;
}

export interface AddDependentRequest {
  name: string;
  relationship: string;
  dateOfBirth: string | null;
  gender: string | null;
}

export interface EmployeeNomination {
  id: string;
  name: string;
  relationship: string;
  sharePercentage: number;
  nominationType: 'PF' | 'Gratuity' | 'Both';
  dateOfBirth: string | null;
}

export interface AddNominationRequest {
  name: string;
  relationship: string;
  sharePercentage: number;
  nominationType: string;
  dateOfBirth: string | null;
}

export interface EmployeeDocumentEntry {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  category: string;
  uploadedAt: string;
  requiresSignature: boolean;
  signedAt: string | null;
  signatureName: string | null;
}

export interface OnboardingTaskEntry {
  id: string;
  employeeId: string;
  title: string;
  category: string;
  status: string;
  dueDate: string | null;
  completedAt: string | null;
  createdAt: string;
}

export interface CreateOnboardingTaskRequest {
  title: string;
  category: string;
  dueDate: string | null;
}

export interface OffboardingTaskEntry {
  id: string;
  employeeId: string;
  title: string;
  category: string;
  status: string;
  dueDate: string | null;
  completedAt: string | null;
  createdAt: string;
}

export interface CreateOffboardingTaskRequest {
  title: string;
  category: string;
  dueDate: string | null;
}

export interface ExitInterviewEntry {
  id: string;
  employeeId: string;
  reason: string;
  feedback: string;
  rehireEligible: boolean;
  sentiment: string;
  conductedByUserId: string;
  conductedAt: string;
}

export interface RecordExitInterviewRequest {
  reason: string;
  feedback: string;
  rehireEligible: boolean;
  sentiment: string;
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
  roleName: string | null;
}

export interface ImportRowError {
  rowNumber: number;
  email: string;
  message: string;
}

export interface ImportEmployeesResult {
  totalRows: number;
  successCount: number;
  errors: ImportRowError[];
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

  importCsv(file: File): Promise<ImportEmployeesResult> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<ImportEmployeesResult>(`${this.baseUrl}/import`, form));
  }

  uploadPhoto(id: string, file: File): Promise<void> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/photo`, form));
  }

  photoUrl(id: string): string {
    return `${this.baseUrl}/${id}/photo`;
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

  setProbation(employeeId: string, probationEndDate: string | null): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${employeeId}/probation`, { probationEndDate }));
  }

  confirmEmployee(employeeId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${employeeId}/confirm`, {}));
  }

  assignShift(employeeId: string, shiftId: string | null): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${employeeId}/shift`, { shiftId }));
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

  getDocuments(id: string): Promise<EmployeeDocumentEntry[]> {
    return firstValueFrom(this.http.get<EmployeeDocumentEntry[]>(`${this.baseUrl}/${id}/documents`));
  }

  uploadDocument(id: string, file: File, category: string, requiresSignature = false): Promise<string> {
    const form = new FormData();
    form.append('file', file);
    form.append('category', category);
    form.append('requiresSignature', String(requiresSignature));
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/documents`, form));
  }

  async downloadDocument(id: string, document: EmployeeDocumentEntry): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/${id}/documents/${document.id}/download`, { responseType: 'blob' })
    );
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = document.fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  deleteDocument(id: string, documentId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}/documents/${documentId}`));
  }

  getOnboardingTasks(id: string): Promise<OnboardingTaskEntry[]> {
    return firstValueFrom(this.http.get<OnboardingTaskEntry[]>(`${this.baseUrl}/${id}/onboarding-tasks`));
  }

  createOnboardingTask(id: string, request: CreateOnboardingTaskRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/onboarding-tasks`, request));
  }

  completeOnboardingTask(id: string, taskId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/onboarding-tasks/${taskId}/complete`, {}));
  }

  reopenOnboardingTask(id: string, taskId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/onboarding-tasks/${taskId}/reopen`, {}));
  }

  deleteOnboardingTask(id: string, taskId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}/onboarding-tasks/${taskId}`));
  }

  getOffboardingTasks(id: string): Promise<OffboardingTaskEntry[]> {
    return firstValueFrom(this.http.get<OffboardingTaskEntry[]>(`${this.baseUrl}/${id}/offboarding-tasks`));
  }

  createOffboardingTask(id: string, request: CreateOffboardingTaskRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/offboarding-tasks`, request));
  }

  completeOffboardingTask(id: string, taskId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/offboarding-tasks/${taskId}/complete`, {}));
  }

  reopenOffboardingTask(id: string, taskId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/offboarding-tasks/${taskId}/reopen`, {}));
  }

  deleteOffboardingTask(id: string, taskId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}/offboarding-tasks/${taskId}`));
  }

  getAssets(id: string): Promise<Asset[]> {
    return firstValueFrom(this.http.get<Asset[]>(`${this.baseUrl}/${id}/assets`));
  }

  getExitInterview(id: string): Promise<ExitInterviewEntry | null> {
    return firstValueFrom(this.http.get<ExitInterviewEntry | null>(`${this.baseUrl}/${id}/exit-interview`));
  }

  recordExitInterview(id: string, request: RecordExitInterviewRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/exit-interview`, request));
  }

  getCases(id: string): Promise<EmployeeCase[]> {
    return firstValueFrom(this.http.get<EmployeeCase[]>(`${this.baseUrl}/${id}/cases`));
  }

  getSkills(id: string): Promise<EmployeeSkill[]> {
    return firstValueFrom(this.http.get<EmployeeSkill[]>(`${this.baseUrl}/${id}/skills`));
  }

  assignSkill(id: string, skillId: string, proficiency: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/skills`, { skillId, proficiency }));
  }

  removeSkill(id: string, employeeSkillId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}/skills/${employeeSkillId}`));
  }

  getDependents(id: string): Promise<EmployeeDependent[]> {
    return firstValueFrom(this.http.get<EmployeeDependent[]>(`${this.baseUrl}/${id}/dependents`));
  }

  addDependent(id: string, request: AddDependentRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/dependents`, request));
  }

  updateDependent(id: string, depId: string, request: AddDependentRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}/dependents/${depId}`, request));
  }

  deleteDependent(id: string, depId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}/dependents/${depId}`));
  }

  getNominations(id: string): Promise<EmployeeNomination[]> {
    return firstValueFrom(this.http.get<EmployeeNomination[]>(`${this.baseUrl}/${id}/nominations`));
  }

  addNomination(id: string, request: AddNominationRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/nominations`, request));
  }

  updateNomination(id: string, nomId: string, request: AddNominationRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}/nominations/${nomId}`, request));
  }

  deleteNomination(id: string, nomId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}/nominations/${nomId}`));
  }

  getCertifications(id: string): Promise<Certification[]> {
    return firstValueFrom(this.http.get<Certification[]>(`${this.baseUrl}/${id}/certifications`));
  }

  addCertification(id: string, request: AddCertificationRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/certifications`, request));
  }

  deleteCertification(id: string, certificationId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}/certifications/${certificationId}`));
  }

  startNoticePeriod(employeeId: string, resignationDate: string, noticePeriodDays: number): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${employeeId}/notice-period`, { resignationDate, noticePeriodDays }));
  }

  cancelNoticePeriod(employeeId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${employeeId}/notice-period`));
  }
}
