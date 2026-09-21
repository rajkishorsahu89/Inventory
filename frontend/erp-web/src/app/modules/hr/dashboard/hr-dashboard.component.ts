import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AvatarComponent } from '../../../shared/components/avatar.component';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { AttendanceAdminService } from '../attendance/attendance-admin.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { EmployeeCaseService } from '../employee-cases/employee-case.service';
import { LeaveAdminService, LeaveRequestAdmin } from '../leave/leave-admin.service';
import { JobPosting, RecruitmentService } from '../recruitment/recruitment.service';
import { Survey, SurveyService } from '../surveys/survey.service';

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-hr-dashboard',
  standalone: true,
  imports: [
    DatePipe, RouterLink, AvatarComponent, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './hr-dashboard.component.html',
})
export class HrDashboardComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly attendanceAdminService = inject(AttendanceAdminService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly caseService = inject(EmployeeCaseService);
  private readonly recruitmentService = inject(RecruitmentService);
  private readonly surveyService = inject(SurveyService);

  loading = signal(true);

  employees = signal<Employee[]>([]);
  checkedInToday = signal(0);
  pendingLeave = signal<LeaveRequestAdmin[]>([]);
  jobPostings = signal<JobPosting[]>([]);
  surveys = signal<Survey[]>([]);

  // Hidden entirely (not shown as zero) for a viewer without EmployeeCase.View —
  // same defensive pattern as employee-detail.component's casesAvailable.
  casesAvailable = signal(true);
  openCasesCount = signal(0);

  totalEmployees = computed(() => this.employees().length);
  activeEmployees = computed(() => this.employees().filter((e) => e.status === 'Active').length);
  onLeaveToday = computed(() => this.employees().filter((e) => e.status === 'OnLeave').length);

  openPostings = computed(() => this.jobPostings().filter((p) => p.status === 'Open'));
  openApplicantCount = computed(() => this.openPostings().reduce((sum, p) => sum + p.applicationCount, 0));

  activeSurveys = computed(() => this.surveys().filter((s) => s.status === 'Published'));

  recentJoiners = computed(() =>
    [...this.employees()]
      .sort((a, b) => (a.dateOfJoining < b.dateOfJoining ? 1 : -1))
      .slice(0, 5),
  );

  async ngOnInit(): Promise<void> {
    const [employees, attendanceToday, pendingLeave, jobPostings, surveys] = await Promise.allSettled([
      this.employeeService.getAll(),
      this.attendanceAdminService.getForDate(todayIso()),
      this.leaveAdminService.getPending(),
      this.recruitmentService.getJobPostings(),
      this.surveyService.getAll(),
    ]);

    if (employees.status === 'fulfilled') this.employees.set(employees.value);
    if (attendanceToday.status === 'fulfilled') this.checkedInToday.set(attendanceToday.value.length);
    if (pendingLeave.status === 'fulfilled') this.pendingLeave.set(pendingLeave.value);
    if (jobPostings.status === 'fulfilled') this.jobPostings.set(jobPostings.value);
    if (surveys.status === 'fulfilled') this.surveys.set(surveys.value);

    try {
      const cases = await this.caseService.getAll();
      this.openCasesCount.set(cases.filter((c) => c.status === 'Open').length);
    } catch {
      this.casesAvailable.set(false);
    }

    this.loading.set(false);
  }
}
