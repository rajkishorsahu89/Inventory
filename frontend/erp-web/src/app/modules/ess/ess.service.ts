import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';
import { Asset } from '../hr/assets/asset.service';
import { AddDependentRequest, AddNominationRequest, Employee, EmployeeDependent, EmployeeNomination } from '../hr/employees/employee.service';
import { AddCertificationRequest, Certification, EmployeeSkill } from '../hr/skills/skill.service';
import { Survey, SurveyAnswerItem } from '../hr/surveys/survey.service';

export interface AttendanceRecord {
  id: string;
  employeeId: string;
  date: string;
  checkInAt: string;
  checkOutAt: string | null;
  source: string;
  sessionCount: number;
}

export interface MyShiftEntry {
  id: string;
  employeeId: string;
  employeeName: string;
  shiftId: string;
  shiftName: string;
  shiftStartTime: string;
  shiftEndTime: string;
  date: string;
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
  carriedForward: number;
  used: number;
  remaining: number;
}

export interface PayslipSummary {
  payrollRunId: string;
  payPeriodMonth: number;
  payPeriodYear: number;
  runStatus: string;
  runType: string;
  runDate: string;
  netPay: number;
}

export interface Payslip {
  payrollRunId: string;
  payPeriodMonth: number;
  payPeriodYear: number;
  runStatus: string;
  runType: string;
  runDate: string;
  basic: number;
  hra: number;
  specialAllowance: number;
  ltaAllowance: number;
  mobileAllowance: number;
  petrolAllowance: number;
  driverAllowance: number;
  professionalImprovementAllowance: number;
  internetAllowance: number;
  mealAllowance: number;
  grossPay: number;
  lopDays: number;
  lopDeduction: number;
  pfEmployeeContribution: number;
  pfEmployerContribution: number;
  pensionContribution: number;
  esiEmployeeDeduction: number;
  esiEmployerContribution: number;
  taxDeducted: number;
  professionalTaxDeducted: number;
  loanDeduction: number;
  reimbursementAmount: number;
  bonusAmount: number;
  gratuityAmount: number;
  leaveEncashmentAmount: number;
  netPay: number;
}

export interface RequestSalaryRevision {
  proposedBasic: number;
  proposedHra: number;
  proposedSpecialAllowance: number;
  effectiveFrom: string;
  reason: string;
}

export interface InsurancePlan {
  id: string;
  name: string;
  provider: string;
  type: string;
  coverageAmount: number;
  monthlyPremium: number;
  isActive: boolean;
}

export interface InsuranceEnrollment {
  id: string;
  employeeId: string;
  planId: string;
  planName: string;
  planType: string;
  monthlyPremium: number;
  status: string;
  enrolledAt: string;
  cancelledAt: string | null;
}

export interface Loan {
  id: string;
  employeeId: string;
  principalAmount: number;
  monthlyEmi: number;
  purpose: string;
  status: string;
  requestedAt: string;
  disbursedOn: string | null;
  outstandingBalance: number;
}

export interface RequestLoanRequest {
  principalAmount: number;
  monthlyEmi: number;
  purpose: string;
}

export interface ReimbursementClaim {
  id: string;
  employeeId: string;
  category: string;
  amount: number;
  claimDate: string;
  description: string;
  invoiceNumber: string | null;
  billDate: string | null;
  status: string;
  requestedAt: string;
}

export interface SubmitClaimRequest {
  category: string;
  amount: number;
  claimDate: string;
  description: string;
  invoiceNumber?: string;
  billDate?: string;
}

export interface ReimbursementReceipt {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedAt: string;
}

export interface EmployeeDocument {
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

export type TaxRegime = 'Old' | 'New';

export interface EmployeeTaxDeclaration {
  id: string;
  employeeId: string;
  financialYearStartYear: number;
  rentPaidAnnual: number;
  isMetroCity: boolean;
  ppfAmount: number;
  elssAmount: number;
  lifeInsurancePremiumAmount: number;
  homeLoanPrincipalAmount: number;
  tuitionFeesAmount: number;
  otherSection80CAmount: number;
  section80CAmount: number;
  section80DSelfAndFamily: number;
  section80DParents: number;
  homeLoanInterestAmount: number;
  npsContributionAmount: number;
  educationLoanInterestAmount: number;
  donation80GAmount: number;
  regime: TaxRegime;
  status: string;
  submittedAt: string;
  rejectionReason: string | null;
}

export interface SalaryStructure {
  id: string;
  employeeId: string;
  basic: number;
  hra: number;
  specialAllowance: number;
  gross: number;
  effectiveFrom: string;
}

export interface PayrollItemPeriod {
  payPeriodMonth: number;
  payPeriodYear: number;
  basic: number;
  hra: number;
  specialAllowance: number;
  grossPay: number;
  bonusAmount: number;
  pfEmployeeContribution: number;
  esiEmployeeDeduction: number;
  taxDeducted: number;
}

export interface TaxAnnualBreakup {
  grossSalary: number;
  standardDeduction: number;
  hraExemption: number;
  section80CAmount: number;
  section80DAmount: number;
  section24BAmount: number;
  section80CCD1BAmount: number;
  section80EAmount: number;
  section80GAmount: number;
  taxableIncome: number;
  totalTaxLiability: number;
  regime: TaxRegime;
  priorEmployerIncome: number;
  priorEmployerTaxDeducted: number;
  surcharge: number;
  section87ARebate: number;
}

export interface TaxComputationResult {
  breakup: TaxAnnualBreakup;
  isProjected: boolean;
  annualCtc: number;
}

export interface PriorEmployerIncome {
  id: string;
  employeeId: string;
  financialYearStartYear: number;
  employerName: string;
  incomeEarned: number;
  taxDeducted: number;
  status: string;
  submittedAt: string;
  rejectionReason: string | null;
}

export interface SubmitPriorEmployerIncomeRequest {
  financialYearStartYear: number;
  employerName: string;
  incomeEarned: number;
  taxDeducted: number;
}

export interface AmendPriorEmployerIncomeRequest {
  employerName: string;
  incomeEarned: number;
  taxDeducted: number;
}

export interface TaxProofDocument {
  id: string;
  employeeId: string;
  financialYearStartYear: number;
  category: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedAt: string;
  month: number | null;
  year: number | null;
  referenceNumber: string | null;
  reviewStatus: 'Pending' | 'Accepted' | 'Rejected' | 'ResubmissionRequired';
  reviewedAt: string | null;
  rejectionNote: string | null;
}

export interface ProofSubmission {
  id: string;
  employeeId: string;
  financialYearStartYear: number;
  status: 'Draft' | 'Submitted' | 'Approved' | 'ResubmissionRequired';
  submittedAt: string | null;
  updatedAt: string;
  reviewedAt: string | null;
  reviewNotes: string | null;
}

export interface SubmitTaxDeclarationRequest {
  financialYearStartYear: number;
  rentPaidAnnual: number;
  isMetroCity: boolean;
  ppfAmount: number;
  elssAmount: number;
  lifeInsurancePremiumAmount: number;
  homeLoanPrincipalAmount: number;
  tuitionFeesAmount: number;
  otherSection80CAmount: number;
  section80DSelfAndFamily: number;
  section80DParents: number;
  regime: TaxRegime;
  homeLoanInterestAmount?: number;
  npsContributionAmount?: number;
  educationLoanInterestAmount?: number;
  donation80GAmount?: number;
}

// Always Type "Grievance" on this side — see EssController.RaiseCase, which
// hardcodes it server-side too. Disciplinary case types never appear here.
export interface EmployeeCase {
  id: string;
  employeeId: string;
  type: string;
  description: string;
  relatedParty: string | null;
  status: string;
  resolutionNotes: string | null;
  resolvedAt: string | null;
  createdAt: string;
}

export interface RaiseCaseRequest {
  description: string;
  relatedParty: string | null;
}

export interface OnboardingTask {
  id: string;
  employeeId: string;
  title: string;
  category: string;
  status: string;
  dueDate: string | null;
  completedAt: string | null;
  createdAt: string;
}

export interface TeamMember {
  id: string;
  employeeCode: string;
  firstName: string;
  lastName: string;
  email: string;
  designationName: string | null;
  departmentName: string | null;
  status: string;
}

export interface Goal {
  id: string;
  employeeId: string;
  employeeName: string;
  title: string;
  description: string | null;
  dueDate: string | null;
  status: string;
  progressPercent: number;
  createdAt: string;
  updatedAt: string;
}

export interface CreateGoalRequest {
  title: string;
  description: string | null;
  dueDate: string | null;
}

export interface Review {
  id: string;
  employeeId: string;
  employeeName: string;
  reviewerId: string;
  reviewerName: string;
  periodStart: string;
  periodEnd: string;
  status: string;
  overallRating: number | null;
  managerComments: string | null;
  employeeComments: string | null;
  selfRating: number | null;
  selfComments: string | null;
  createdAt: string;
  submittedAt: string | null;
  acknowledgedAt: string | null;
  selfAssessedAt: string | null;
}

export interface TrainingEnrollment {
  id: string;
  trainingId: string;
  trainingTitle: string;
  trainingCategory: string | null;
  durationHours: number | null;
  employeeId: string;
  employeeName: string;
  status: 'Enrolled' | 'Completed' | 'Dropped';
  enrolledAt: string;
  completedAt: string | null;
  score: number | null;
  notes: string | null;
}

export interface UpdateMyPersonalDetailsRequest {
  personalPhone: string | null;
  personalEmail: string | null;
  address: string | null;
  emergencyContactName: string | null;
  emergencyContactRelationship: string | null;
  emergencyContactPhone: string | null;
}

@Injectable({ providedIn: 'root' })
export class EssService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/ess/me`;

  getMyProfile(): Promise<Employee> {
    return firstValueFrom(this.http.get<Employee>(this.baseUrl));
  }

  updateMyPersonalDetails(request: UpdateMyPersonalDetailsRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/personal-details`, request));
  }

  getMyAttendance(): Promise<AttendanceRecord[]> {
    return firstValueFrom(this.http.get<AttendanceRecord[]>(`${this.baseUrl}/attendance`));
  }

  getMyShiftRota(from: string, to: string): Promise<MyShiftEntry[]> {
    return firstValueFrom(this.http.get<MyShiftEntry[]>(`${this.baseUrl}/shift-rota`, { params: { from, to } }));
  }

  checkIn(coords?: { latitude: number; longitude: number }): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/attendance/check-in`, {
      source: 'Web',
      latitude: coords?.latitude ?? null,
      longitude: coords?.longitude ?? null,
    }));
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

  async downloadMyPayslipPdf(payrollRunId: string, fileName: string): Promise<void> {
    const blob = await firstValueFrom(this.http.get(`${this.baseUrl}/payslips/${payrollRunId}/pdf`, { responseType: 'blob' }));
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  async getMyPayslipBlobUrl(payrollRunId: string): Promise<string> {
    const blob = await firstValueFrom(this.http.get(`${this.baseUrl}/payslips/${payrollRunId}/pdf`, { responseType: 'blob' }));
    return URL.createObjectURL(blob);
  }

  getMyLoans(): Promise<Loan[]> {
    return firstValueFrom(this.http.get<Loan[]>(`${this.baseUrl}/loans`));
  }

  requestLoan(request: RequestLoanRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/loans`, request));
  }

  getInsurancePlans(): Promise<InsurancePlan[]> {
    return firstValueFrom(this.http.get<InsurancePlan[]>(`${this.baseUrl}/insurance/plans`));
  }

  getMyInsuranceEnrollments(): Promise<InsuranceEnrollment[]> {
    return firstValueFrom(this.http.get<InsuranceEnrollment[]>(`${this.baseUrl}/insurance/enrollments`));
  }

  enrolInInsurance(planId: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/insurance/enrollments`, { planId }));
  }

  cancelInsuranceEnrollment(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/insurance/enrollments/${id}/cancel`, {}));
  }

  getMyClaims(): Promise<ReimbursementClaim[]> {
    return firstValueFrom(this.http.get<ReimbursementClaim[]>(`${this.baseUrl}/reimbursement-claims`));
  }

  submitClaim(request: SubmitClaimRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/reimbursement-claims`, request));
  }

  getClaimReceipts(claimId: string): Promise<ReimbursementReceipt[]> {
    return firstValueFrom(this.http.get<ReimbursementReceipt[]>(`${this.baseUrl}/reimbursement-claims/${claimId}/receipts`));
  }

  uploadClaimReceipt(claimId: string, file: File): Promise<string> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/reimbursement-claims/${claimId}/receipts`, form));
  }

  async downloadClaimReceipt(claimId: string, receipt: ReimbursementReceipt): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/reimbursement-claims/${claimId}/receipts/${receipt.id}/download`, { responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = receipt.fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  deleteClaimReceipt(claimId: string, receiptId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/reimbursement-claims/${claimId}/receipts/${receiptId}`));
  }

  getMySalaryStructure(): Promise<SalaryStructure | null> {
    return firstValueFrom(this.http.get<SalaryStructure | null>(`${this.baseUrl}/salary-structure`));
  }

  requestSalaryRevision(body: RequestSalaryRevision): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/salary-revision/request`, body));
  }

  getMyEarnings(financialYearStartYear: number): Promise<PayrollItemPeriod[]> {
    return firstValueFrom(this.http.get<PayrollItemPeriod[]>(`${this.baseUrl}/earnings`, { params: { financialYearStartYear } }));
  }

  getMyTaxComputation(financialYearStartYear: number): Promise<TaxComputationResult | null> {
    return firstValueFrom(
      this.http.get<TaxComputationResult | null>(`${this.baseUrl}/tax-computation`, { params: { financialYearStartYear } }),
    );
  }

  getMyTaxDeclaration(financialYearStartYear: number): Promise<EmployeeTaxDeclaration | null> {
    return firstValueFrom(
      this.http.get<EmployeeTaxDeclaration | null>(`${this.baseUrl}/tax-declaration`, { params: { financialYearStartYear } }),
    );
  }

  saveTaxDeclarationDraft(request: SubmitTaxDeclarationRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/tax-declaration/draft`, request));
  }

  submitTaxDeclaration(request: SubmitTaxDeclarationRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/tax-declaration`, request));
  }

  getMyProofDocuments(financialYearStartYear: number): Promise<TaxProofDocument[]> {
    return firstValueFrom(this.http.get<TaxProofDocument[]>(`${this.baseUrl}/tax-proof-documents`, { params: { financialYearStartYear } }));
  }

  uploadProofDocument(financialYearStartYear: number, category: string, file: File, month?: number, year?: number, referenceNumber?: string): Promise<string> {
    const form = new FormData();
    form.append('file', file);
    form.append('category', category);
    form.append('financialYearStartYear', String(financialYearStartYear));
    if (month != null) form.append('month', String(month));
    if (year != null) form.append('year', String(year));
    if (referenceNumber) form.append('referenceNumber', referenceNumber);
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/tax-proof-documents`, form));
  }

  async downloadProofDocument(doc: TaxProofDocument): Promise<void> {
    const blob = await firstValueFrom(this.http.get(`${this.baseUrl}/tax-proof-documents/${doc.id}/download`, { responseType: 'blob' }));
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = doc.fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  deleteProofDocument(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/tax-proof-documents/${id}`));
  }

  updateProofDocumentReferenceNumber(id: string, referenceNumber: string | null): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${this.baseUrl}/tax-proof-documents/${id}/reference-number`, { referenceNumber }));
  }

  getMyProofSubmission(financialYearStartYear: number): Promise<ProofSubmission | null> {
    return firstValueFrom(this.http.get<ProofSubmission | null>(`${this.baseUrl}/tax-proof-submission`, { params: { financialYearStartYear } }));
  }

  saveMyProofDraft(financialYearStartYear: number): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/tax-proof-submission/draft`, null, { params: { financialYearStartYear } }));
  }

  submitMyProofs(financialYearStartYear: number): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/tax-proof-submission`, null, { params: { financialYearStartYear } }));
  }

  getMyPriorEmployerIncomes(financialYearStartYear: number): Promise<PriorEmployerIncome[]> {
    return firstValueFrom(
      this.http.get<PriorEmployerIncome[]>(`${this.baseUrl}/prior-employer-income`, { params: { financialYearStartYear } }),
    );
  }

  submitPriorEmployerIncome(request: SubmitPriorEmployerIncomeRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/prior-employer-income`, request));
  }

  amendPriorEmployerIncome(id: string, request: AmendPriorEmployerIncomeRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/prior-employer-income/${id}/amend`, request));
  }

  async downloadMyForm16(financialYearStartYear: number, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/form16?financialYearStartYear=${financialYearStartYear}`, { responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  getMyDocuments(): Promise<EmployeeDocument[]> {
    return firstValueFrom(this.http.get<EmployeeDocument[]>(`${this.baseUrl}/documents`));
  }

  async downloadMyDocument(document: EmployeeDocument): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/documents/${document.id}/download`, { responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = window.document.createElement('a');
    link.href = url;
    link.download = document.fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  signDocument(documentId: string, signatureName: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/documents/${documentId}/sign`, { signatureName }));
  }

  getMyAssets(): Promise<Asset[]> {
    return firstValueFrom(this.http.get<Asset[]>(`${this.baseUrl}/assets`));
  }

  acknowledgeAsset(assetId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/assets/${assetId}/acknowledge`, {}));
  }

  getMyOnboardingTasks(): Promise<OnboardingTask[]> {
    return firstValueFrom(this.http.get<OnboardingTask[]>(`${this.baseUrl}/onboarding-tasks`));
  }

  completeOnboardingTask(taskId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/onboarding-tasks/${taskId}/complete`, {}));
  }

  getMyTeamMembers(): Promise<TeamMember[]> {
    return firstValueFrom(this.http.get<TeamMember[]>(`${this.baseUrl}/team-members`));
  }

  getMySkills(): Promise<EmployeeSkill[]> {
    return firstValueFrom(this.http.get<EmployeeSkill[]>(`${this.baseUrl}/skills`));
  }

  addMySkill(request: { skillId?: string; skillName?: string; proficiency: string }): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/skills`, request));
  }

  removeMySkill(employeeSkillId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/skills/${employeeSkillId}`));
  }

  getMyCertifications(): Promise<Certification[]> {
    return firstValueFrom(this.http.get<Certification[]>(`${this.baseUrl}/certifications`));
  }

  addMyCertification(request: AddCertificationRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/certifications`, request));
  }

  deleteMyCertification(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/certifications/${id}`));
  }

  getMyActiveSurveys(): Promise<Survey[]> {
    return firstValueFrom(this.http.get<Survey[]>(`${this.baseUrl}/surveys`));
  }

  respondToSurvey(surveyId: string, answers: SurveyAnswerItem[], comment: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/surveys/${surveyId}/respond`, { answers, comment }));
  }

  respondToSurveyLegacy(surveyId: string, score: number, comment: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/surveys/${surveyId}/respond`, { score, comment }));
  }

  getMyCases(): Promise<EmployeeCase[]> {
    return firstValueFrom(this.http.get<EmployeeCase[]>(`${this.baseUrl}/cases`));
  }

  raiseCase(request: RaiseCaseRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/cases`, request));
  }

  getMyGoals(): Promise<Goal[]> {
    return firstValueFrom(this.http.get<Goal[]>(`${this.baseUrl}/goals`));
  }

  createGoal(request: CreateGoalRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/goals`, request));
  }

  updateGoalProgress(goalId: string, progressPercent: number): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/goals/${goalId}/progress`, { progressPercent }));
  }

  cancelGoal(goalId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/goals/${goalId}/cancel`, {}));
  }

  getMyReviews(): Promise<Review[]> {
    return firstValueFrom(this.http.get<Review[]>(`${this.baseUrl}/reviews`));
  }

  submitSelfAssessment(reviewId: string, selfRating: number, selfComments: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/reviews/${reviewId}/self-assess`, { selfRating, selfComments }));
  }

  acknowledgeReview(reviewId: string, employeeComments: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/reviews/${reviewId}/acknowledge`, { employeeComments }));
  }

  getMyTraining(): Promise<TrainingEnrollment[]> {
    return firstValueFrom(this.http.get<TrainingEnrollment[]>(`${this.baseUrl}/training`));
  }

  getMyDependents(): Promise<EmployeeDependent[]> {
    return firstValueFrom(this.http.get<EmployeeDependent[]>(`${this.baseUrl}/dependents`));
  }

  addMyDependent(request: AddDependentRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/dependents`, request));
  }

  updateMyDependent(id: string, request: AddDependentRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/dependents/${id}`, request));
  }

  deleteMyDependent(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/dependents/${id}`));
  }

  getMyNominations(): Promise<EmployeeNomination[]> {
    return firstValueFrom(this.http.get<EmployeeNomination[]>(`${this.baseUrl}/nominations`));
  }

  addMyNomination(request: AddNominationRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/nominations`, request));
  }

  updateMyNomination(id: string, request: AddNominationRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/nominations/${id}`, request));
  }

  deleteMyNomination(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/nominations/${id}`));
  }
}
