import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { moduleGuard } from './core/modules/module.guard';
import { permissionGuard } from './core/auth/permission.guard';
import { ShellComponent } from './layout/shell.component';
import { candidatePortalGuard } from './modules/careers/candidate-portal.guard';
import { supplierPortalGuard } from './modules/supplier-portal/supplier-portal.guard';
import { customerPortalGuard } from './modules/customer-portal/customer-portal.guard';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./pages/landing/landing.component').then((m) => m.LandingComponent),
  },
  {
    path: 'signup',
    loadComponent: () => import('./pages/auth/auth.component').then((m) => m.AuthComponent),
  },
  {
    path: 'login',
    loadComponent: () => import('./pages/auth/auth.component').then((m) => m.AuthComponent),
    data: { tab: 'login' },
  },
  {
    path: 'forgot-password',
    loadComponent: () => import('./pages/auth/forgot-password.component').then((m) => m.ForgotPasswordComponent),
  },
  {
    path: 'auth/sso-complete',
    loadComponent: () => import('./pages/auth/sso-complete.component').then((m) => m.SsoCompleteComponent),
  },
  {
    path: 'auth/sso-error',
    loadComponent: () => import('./pages/auth/sso-error.component').then((m) => m.SsoErrorComponent),
  },
  {
    path: 'reset-password',
    loadComponent: () => import('./pages/auth/reset-password.component').then((m) => m.ResetPasswordComponent),
  },
  {
    path: 'careers/:orgId',
    loadComponent: () => import('./modules/careers/careers.component').then((m) => m.CareersComponent),
  },
  {
    path: 'careers/:orgId/postings/:postingId',
    loadComponent: () => import('./modules/careers/career-apply.component').then((m) => m.CareerApplyComponent),
  },
  {
    path: 'careers/:orgId/login',
    loadComponent: () => import('./modules/careers/careers-login.component').then((m) => m.CareersLoginComponent),
  },
  {
    path: 'careers/:orgId/login/verify',
    loadComponent: () => import('./modules/careers/careers-login-verify.component').then((m) => m.CareersLoginVerifyComponent),
  },
  {
    path: 'careers/:orgId/portal',
    loadComponent: () => import('./modules/careers/career-portal.component').then((m) => m.CareerPortalComponent),
    canActivate: [candidatePortalGuard],
  },
  {
    path: 'customers/:orgId/login',
    loadComponent: () => import('./modules/customer-portal/customer-portal-login.component').then((m) => m.CustomerPortalLoginComponent),
  },
  {
    path: 'customers/:orgId/login/verify',
    loadComponent: () => import('./modules/customer-portal/customer-portal-login-verify.component').then((m) => m.CustomerPortalLoginVerifyComponent),
  },
  {
    path: 'customers/:orgId/portal',
    loadComponent: () => import('./modules/customer-portal/customer-portal.component').then((m) => m.CustomerPortalComponent),
    canActivate: [customerPortalGuard],
  },
  // Universal supplier portal (no org ID required)
  {
    path: 'supplier-portal',
    loadComponent: () => import('./modules/supplier-portal/supplier-portal-login-global.component').then((m) => m.SupplierPortalLoginGlobalComponent),
  },
  {
    path: 'supplier-portal/verify',
    loadComponent: () => import('./modules/supplier-portal/supplier-portal-verify-global.component').then((m) => m.SupplierPortalVerifyGlobalComponent),
  },
  // Org-slug portal (after login)
  {
    path: 'suppliers/:orgId/portal',
    loadComponent: () => import('./modules/supplier-portal/supplier-portal.component').then((m) => m.SupplierPortalComponent),
    canActivate: [supplierPortalGuard],
  },
  // Legacy login routes — kept so old in-flight magic links still resolve
  {
    path: 'suppliers/:orgId/login',
    loadComponent: () => import('./modules/supplier-portal/supplier-portal-login.component').then((m) => m.SupplierPortalLoginComponent),
  },
  {
    path: 'suppliers/:orgId/login/verify',
    loadComponent: () => import('./modules/supplier-portal/supplier-portal-login-verify.component').then((m) => m.SupplierPortalLoginVerifyComponent),
  },
  {
    path: 'subscriptions/portal/request-access',
    loadComponent: () => import('./modules/subscriptions/subscription-portal-request.component').then((m) => m.SubscriptionPortalRequestComponent),
  },
  {
    path: 'subscriptions/portal/:token',
    loadComponent: () => import('./modules/subscriptions/subscription-portal.component').then((m) => m.SubscriptionPortalComponent),
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'desktop' },

      // ── Always-available shell pages ─────────────────────────────────────
      {
        path: 'desktop',
        loadComponent: () => import('./pages/desktop/desktop.component').then((m) => m.DesktopComponent),
      },
      {
        path: 'unauthorized',
        loadComponent: () => import('./pages/unauthorized/unauthorized.component').then((m) => m.UnauthorizedComponent),
      },
      {
        path: 'reports',
        loadComponent: () => import('./pages/reports/reports.component').then((m) => m.ReportsComponent),
      },
      {
        path: 'account/security',
        loadComponent: () =>
          import('./pages/account/security-settings.component').then((m) => m.SecuritySettingsComponent),
      },
      {
        path: 'team/users',
        redirectTo: '/organisation/users',
        pathMatch: 'full',
      },
      {
        path: 'team/users/new',
        loadComponent: () => import('./modules/team/user-form.component').then((m) => m.UserFormComponent),
      },
      {
        path: 'team/roles',
        loadComponent: () =>
          import('./modules/team/role-permissions.component').then((m) => m.RolePermissionsComponent),
      },

      // ── Organisation admin ────────────────────────────────────────────────
      {
        path: 'organisation/email',
        loadComponent: () => import('./modules/organisation/email/email-shell.component').then((m) => m.EmailShellComponent),
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'communications' },
          {
            path: 'communications',
            loadComponent: () => import('./modules/organisation/email/communications/communications.component').then((m) => m.CommunicationsComponent),
          },
          {
            path: 'queue',
            loadComponent: () => import('./modules/organisation/email/queue/email-queue.component').then((m) => m.EmailQueueComponent),
          },
          {
            path: 'accounts',
            loadComponent: () => import('./modules/organisation/email/accounts/email-accounts.component').then((m) => m.EmailAccountsComponent),
          },
          {
            path: 'accounts/new',
            loadComponent: () => import('./modules/organisation/email/accounts/email-account-form.component').then((m) => m.EmailAccountFormComponent),
          },
          {
            path: 'templates',
            loadComponent: () => import('./modules/organisation/email/templates/email-templates.component').then((m) => m.EmailTemplatesComponent),
          },
          {
            path: 'templates/custom/new',
            loadComponent: () => import('./modules/organisation/email/templates/saved-email-template-form.component').then((m) => m.SavedEmailTemplateFormComponent),
          },
          {
            path: 'templates/custom/:id',
            loadComponent: () => import('./modules/organisation/email/templates/saved-email-template-form.component').then((m) => m.SavedEmailTemplateFormComponent),
          },
          {
            path: 'templates/:code',
            loadComponent: () => import('./modules/organisation/email/templates/email-template-form.component').then((m) => m.EmailTemplateFormComponent),
          },
        ],
      },
      {
        path: 'organisation/framework',
        loadComponent: () => import('./modules/organisation/framework/framework.component').then((m) => m.FrameworkComponent),
      },
      {
        path: 'organisation/compliance-profile',
        loadComponent: () =>
          import('./modules/organisation/compliance-profile/compliance-profile.component').then((m) => m.ComplianceProfileComponent),
      },
      {
        path: 'organisation/announcements',
        loadComponent: () =>
          import('./modules/organisation/announcements/announcements.component').then((m) => m.AnnouncementsComponent),
      },
      {
        path: 'organisation/communication',
        loadComponent: () =>
          import('./modules/organisation/communication/communication.component').then((m) => m.CommunicationComponent),
      },
      {
        path: 'organisation/documents',
        loadComponent: () =>
          import('./modules/organisation/documents/organisation-documents.component').then((m) => m.OrganisationDocumentsComponent),
      },
      {
        path: 'organisation/profile',
        loadComponent: () =>
          import('./modules/organisation/organisation-profile/organisation-profile.component').then((m) => m.OrganisationProfileComponent),
      },
      {
        path: 'organisation/sso',
        loadComponent: () =>
          import('./modules/organisation/sso/organisation-sso.component').then((m) => m.OrganisationSsoComponent),
      },
      {
        path: 'organisation/plan',
        loadComponent: () => import('./modules/organisation/plan/plan.component').then((m) => m.PlanComponent),
      },
      {
        path: 'organisation/billing',
        loadComponent: () =>
          import('./modules/organisation/billing/billing-dashboard.component').then((m) => m.BillingDashboardComponent),
      },
      {
        path: 'organisation/billing/plans',
        loadComponent: () =>
          import('./modules/organisation/billing/billing-plans.component').then((m) => m.BillingPlansComponent),
      },
      {
        path: 'organisation/billing/addons',
        loadComponent: () =>
          import('./modules/organisation/billing/billing-addons.component').then((m) => m.BillingAddonsComponent),
      },
      {
        path: 'organisation/billing/invoices',
        loadComponent: () =>
          import('./modules/organisation/billing/billing-invoices.component').then((m) => m.BillingInvoicesComponent),
      },
      {
        path: 'organisation/activity-log',
        loadComponent: () => import('./modules/organisation/activity-log/activity-log.component').then((m) => m.ActivityLogComponent),
      },
      {
        path: 'organisation/ai-settings',
        loadComponent: () =>
          import('./modules/organisation/ai-settings/ai-settings.component').then((m) => m.AiSettingsComponent),
      },
      {
        path: 'organisation/activity-settings',
        loadComponent: () =>
          import('./modules/organisation/activity-settings/activity-settings.component').then((m) => m.ActivitySettingsComponent),
      },
      {
        path: 'organisation/work-schedule',
        loadComponent: () =>
          import('./modules/organisation/work-schedule/work-schedule.component').then((m) => m.WorkScheduleComponent),
      },
      {
        path: 'organisation/audit-log',
        loadComponent: () =>
          import('./pages/audit-log/audit-log.component').then((m) => m.AuditLogComponent),
      },
      {
        path: 'organisation/users',
        loadComponent: () =>
          import('./modules/organisation/users/users.component').then((m) => m.UsersComponent),
      },
      {
        path: 'organisation/roles',
        loadComponent: () =>
          import('./modules/organisation/roles/roles.component').then((m) => m.RolesComponent),
      },
      {
        path: 'organisation/biometric-devices',
        loadComponent: () =>
          import('./modules/organisation/biometric-devices/biometric-devices.component').then((m) => m.BiometricDevicesComponent),
      },
      {
        path: 'organisation/biometric-devices/new',
        loadComponent: () =>
          import('./modules/organisation/biometric-devices/biometric-device-form.component').then((m) => m.BiometricDeviceFormComponent),
      },
      {
        path: 'organisation/biometric-devices/:id',
        loadComponent: () =>
          import('./modules/organisation/biometric-devices/biometric-device-form.component').then((m) => m.BiometricDeviceFormComponent),
      },

      // ── Notifications ─────────────────────────────────────────────────────
      {
        path: 'notifications/preferences',
        loadComponent: () => import('./pages/notifications/notifications-preferences.component').then((m) => m.NotificationsPreferencesComponent),
      },
      // ── Employee self-service (ESS) ───────────────────────────────────────
      {
        path: 'my-workspace',
        loadComponent: () => import('./modules/ess/my-workspace.component').then((m) => m.MyWorkspaceComponent),
      },
      {
        path: 'my-tasks',
        loadComponent: () => import('./modules/ess/my-tasks.component').then((m) => m.MyTasksComponent),
      },
      {
        path: 'my-leave',
        loadComponent: () => import('./modules/ess/my-leave.component').then((m) => m.MyLeaveComponent),
      },
      {
        path: 'my-attendance',
        loadComponent: () => import('./modules/ess/my-attendance.component').then((m) => m.MyAttendanceComponent),
      },
      {
        path: 'my-performance',
        loadComponent: () => import('./modules/ess/my-performance.component').then((m) => m.MyPerformanceComponent),
      },
      {
        path: 'my-payslips',
        loadComponent: () => import('./modules/ess/my-payslips.component').then((m) => m.MyPayslipsComponent),
      },
      {
        path: 'my-loans',
        loadComponent: () => import('./modules/ess/my-loans.component').then((m) => m.MyLoansComponent),
      },
      {
        path: 'my-reimbursements',
        loadComponent: () => import('./modules/ess/my-reimbursements.component').then((m) => m.MyReimbursementsComponent),
      },
      {
        path: 'my-expense-claims',
        loadComponent: () => import('./modules/ess/my-expense-claims.component').then((m) => m.MyExpenseClaimsComponent),
      },
      {
        path: 'my-announcements',
        loadComponent: () => import('./modules/ess/my-announcements.component').then((m) => m.MyAnnouncementsComponent),
      },
      {
        path: 'my-onboarding',
        loadComponent: () => import('./modules/ess/my-onboarding.component').then((m) => m.MyOnboardingComponent),
      },
      {
        path: 'my-team',
        loadComponent: () => import('./modules/ess/my-team.component').then((m) => m.MyTeamComponent),
      },
      {
        path: 'my-goals',
        loadComponent: () => import('./modules/ess/my-goals.component').then((m) => m.MyGoalsComponent),
      },
      {
        path: 'my-insurance',
        loadComponent: () => import('./modules/ess/my-insurance.component').then((m) => m.MyInsuranceComponent),
      },
      {
        path: 'my-tax-declaration',
        loadComponent: () => import('./modules/ess/my-tax-declaration.component').then((m) => m.MyTaxDeclarationComponent),
      },
      {
        path: 'my-documents',
        loadComponent: () => import('./modules/ess/my-documents.component').then((m) => m.MyDocumentsComponent),
      },
      {
        path: 'my-cases',
        loadComponent: () => import('./modules/ess/my-cases.component').then((m) => m.MyCasesComponent),
      },
      {
        path: 'my-training',
        loadComponent: () => import('./modules/ess/my-training.component').then((m) => m.MyTrainingComponent),
      },
      {
        path: 'my-dependents',
        loadComponent: () => import('./modules/ess/my-dependents.component').then((m) => m.MyDependentsComponent),
      },
      {
        path: 'my-nominations',
        loadComponent: () => import('./modules/ess/my-nominations.component').then((m) => m.MyNominationsComponent),
      },

      // ── HR module ─────────────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'HR', requiresPermission: 'ESS.View' },
        children: [
          // ESS-level pages — accessible to any HR module user (Employee / Manager)
          { path: 'hr/calendar', loadComponent: () => import('./modules/hr/calendar/hr-calendar.component').then((m) => m.HrCalendarComponent) },
          { path: 'hr/leave/apply', loadComponent: () => import('./modules/hr/leave/leave-apply.component').then((m) => m.LeaveApplyComponent) },
          { path: 'hr/activity/my', loadComponent: () => import('./modules/hr/activity/my-activity.component').then((m) => m.MyActivityComponent) },
          { path: 'hr/my-team', loadComponent: () => import('./modules/hr/team/my-team.component').then((m) => m.MyTeamComponent) },
          { path: 'hr/my-team/:id', loadComponent: () => import('./modules/hr/team/team-member-detail.component').then((m) => m.TeamMemberDetailComponent) },
          { path: 'hr/team-attendance', loadComponent: () => import('./modules/hr/team/team-attendance.component').then((m) => m.TeamAttendanceComponent) },
          { path: 'hr/team-leave-calendar', loadComponent: () => import('./modules/hr/team/team-leave-calendar.component').then((m) => m.TeamLeaveCalendarComponent) },
          { path: 'hr/team-performance', loadComponent: () => import('./modules/hr/team/team-performance.component').then((m) => m.TeamPerformanceComponent) },

          // HR dashboard — requires Employee.View; redirects managers to My Workspace
          {
            path: 'hr/dashboard',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Employee.View', redirectTo: '/my-workspace' },
            loadComponent: () => import('./modules/hr/dashboard/hr-dashboard.component').then((m) => m.HrDashboardComponent),
          },

          // Employee admin pages — requires Employee.View
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Employee.View' },
            children: [
              { path: 'hr/analytics', loadComponent: () => import('./modules/hr/analytics/people-analytics.component').then((m) => m.PeopleAnalyticsComponent) },
              { path: 'hr/directory', loadComponent: () => import('./modules/hr/directory/employee-directory.component').then((m) => m.EmployeeDirectoryComponent) },
              { path: 'hr/employees', loadComponent: () => import('./modules/hr/employees/employees.component').then((m) => m.EmployeesComponent) },
              { path: 'hr/employees/new', loadComponent: () => import('./modules/hr/employees/employee-form.component').then((m) => m.EmployeeFormComponent) },
              { path: 'hr/employees/:id/edit', loadComponent: () => import('./modules/hr/employees/employee-edit-form.component').then((m) => m.EmployeeEditFormComponent) },
              { path: 'hr/employees/:id', loadComponent: () => import('./modules/hr/employees/employee-detail.component').then((m) => m.EmployeeDetailComponent) },
              { path: 'hr/onboarding/dashboard', loadComponent: () => import('./modules/hr/onboarding/onboarding-dashboard.component').then((m) => m.OnboardingDashboardComponent) },
              { path: 'hr/onboarding', loadComponent: () => import('./modules/hr/onboarding/hr-onboarding.component').then((m) => m.HrOnboardingComponent) },
              { path: 'hr/offboarding', loadComponent: () => import('./modules/hr/offboarding/hr-offboarding.component').then((m) => m.HrOffboardingComponent) },
              { path: 'hr/org-chart', loadComponent: () => import('./modules/hr/org-chart/org-chart.component').then((m) => m.OrgChartComponent) },
              { path: 'hr/departments', loadComponent: () => import('./modules/hr/departments/departments.component').then((m) => m.DepartmentsComponent) },
              { path: 'hr/departments/new', loadComponent: () => import('./modules/hr/departments/department-form.component').then((m) => m.DepartmentFormComponent) },
              { path: 'hr/designations', loadComponent: () => import('./modules/hr/designations/designations.component').then((m) => m.DesignationsComponent) },
              { path: 'hr/designations/new', loadComponent: () => import('./modules/hr/designations/designation-form.component').then((m) => m.DesignationFormComponent) },
              { path: 'hr/branches', loadComponent: () => import('./modules/hr/branches/branches.component').then((m) => m.BranchesComponent) },
              { path: 'hr/branches/new', loadComponent: () => import('./modules/hr/branches/branch-form.component').then((m) => m.BranchFormComponent) },
              { path: 'hr/shifts', loadComponent: () => import('./modules/hr/shifts/shifts.component').then((m) => m.ShiftsComponent) },
              { path: 'hr/shifts/new', loadComponent: () => import('./modules/hr/shifts/shift-form.component').then((m) => m.ShiftFormComponent) },
              { path: 'hr/geo-fence-zones', loadComponent: () => import('./modules/hr/geo-fencing/geo-fence-zones.component').then((m) => m.GeoFenceZonesComponent) },
              { path: 'hr/shift-rota', loadComponent: () => import('./modules/hr/shift-rota/shift-rota.component').then((m) => m.ShiftRotaComponent) },
              { path: 'hr/assets', loadComponent: () => import('./modules/hr/assets/assets.component').then((m) => m.AssetsComponent) },
              { path: 'hr/skills', loadComponent: () => import('./modules/hr/skills/skills.component').then((m) => m.SkillsComponent) },
              { path: 'hr/certifications', loadComponent: () => import('./modules/hr/skills/certifications.component').then((m) => m.CertificationsComponent) },
              { path: 'hr/probation', loadComponent: () => import('./modules/hr/employees/probation.component').then((m) => m.ProbationComponent) },
              { path: 'hr/notice-period', loadComponent: () => import('./modules/hr/employees/notice-period.component').then((m) => m.NoticePeriodComponent) },
              { path: 'hr/shift-swap', loadComponent: () => import('./modules/hr/shifts/shift-swap.component').then((m) => m.ShiftSwapComponent) },
              { path: 'hr/employee-documents', loadComponent: () => import('./modules/hr/employees/hr-employee-documents.component').then((m) => m.HrEmployeeDocumentsComponent) },
              { path: 'hr/training/dashboard', loadComponent: () => import('./modules/hr/training/training-dashboard.component').then((m) => m.TrainingDashboardComponent) },
              { path: 'hr/training', loadComponent: () => import('./modules/hr/training/training.component').then((m) => m.TrainingComponent) },
              { path: 'hr/reports', loadComponent: () => import('./modules/hr/hr-reports.component').then((m) => m.HrReportsComponent) },
            ],
          },

          // Attendance admin — requires Attendance.Manage
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Attendance.Manage' },
            children: [
              { path: 'hr/attendance', loadComponent: () => import('./modules/hr/attendance/attendance-admin.component').then((m) => m.AttendanceAdminComponent) },
              { path: 'hr/attendance/new', loadComponent: () => import('./modules/hr/attendance/attendance-manual-form.component').then((m) => m.AttendanceManualFormComponent) },
              { path: 'hr/attendance/:id/regularize', loadComponent: () => import('./modules/hr/attendance/attendance-regularize-form.component').then((m) => m.AttendanceRegularizeFormComponent) },
              { path: 'hr/attendance/face-enroll', loadComponent: () => import('./modules/hr/attendance/face-enroll.component').then((m) => m.FaceEnrollComponent) },
              { path: 'hr/attendance/face-kiosk', loadComponent: () => import('./modules/hr/attendance/face-kiosk.component').then((m) => m.FaceKioskComponent) },
            ],
          },

          // Attendance view — requires Attendance.View
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Attendance.View' },
            children: [
              { path: 'hr/timesheet', loadComponent: () => import('./modules/hr/timesheet/hr-timesheet.component').then((m) => m.HrTimesheetComponent) },
              { path: 'hr/activity', loadComponent: () => import('./modules/hr/activity/activity-dashboard.component').then((m) => m.ActivityDashboardComponent) },
              { path: 'hr/activity/:employeeId', loadComponent: () => import('./modules/hr/activity/activity-detail.component').then((m) => m.ActivityDetailComponent) },
            ],
          },

          // Leave admin — requires Leave.View
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Leave.View' },
            children: [
              { path: 'hr/leave/dashboard', loadComponent: () => import('./modules/hr/leave/leave-dashboard.component').then((m) => m.LeaveDashboardComponent) },
              { path: 'hr/leave', loadComponent: () => import('./modules/hr/leave/leave-admin.component').then((m) => m.LeaveAdminComponent) },
              { path: 'hr/leave/types', loadComponent: () => import('./modules/hr/leave/leave-types.component').then((m) => m.LeaveTypesComponent) },
              { path: 'hr/leave/balances', loadComponent: () => import('./modules/hr/leave/leave-balance.component').then((m) => m.LeaveBalanceComponent) },
              { path: 'hr/leave/calendar', loadComponent: () => import('./modules/hr/leave/leave-calendar.component').then((m) => m.LeaveCalendarComponent) },
            ],
          },

          // Encashment requests — requires Leave.Approve
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Leave.Approve' },
            children: [
              { path: 'hr/leave/encashment-requests', loadComponent: () => import('./modules/hr/leave/leave-encashment-requests.component').then((m) => m.LeaveEncashmentRequestsComponent) },
            ],
          },

          // Leave approvals — requires Leave.Approve (admin) or Leave.ApproveTeam (manager)
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: ['Leave.Approve', 'Leave.ApproveTeam'] },
            children: [
              { path: 'hr/approvals', loadComponent: () => import('./modules/hr/approvals/approvals.component').then((m) => m.ApprovalsComponent) },
            ],
          },

          // Holiday admin — requires Holiday.Manage
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Holiday.Manage' },
            children: [
              { path: 'hr/holidays', loadComponent: () => import('./modules/hr/holidays/holidays.component').then((m) => m.HolidaysComponent) },
              { path: 'hr/holidays/new', loadComponent: () => import('./modules/hr/holidays/holiday-form.component').then((m) => m.HolidayFormComponent) },
            ],
          },

          // Surveys — requires Survey.View
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Survey.View' },
            children: [
              { path: 'hr/surveys', loadComponent: () => import('./modules/hr/surveys/surveys.component').then((m) => m.SurveysComponent) },
            ],
          },

          // Review cycle admin — requires Review.ManageCycle
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Review.ManageCycle' },
            children: [
              { path: 'hr/review-cycles/dashboard', loadComponent: () => import('./modules/hr/performance/review-cycles-dashboard.component').then((m) => m.ReviewCyclesDashboardComponent) },
              { path: 'hr/review-cycles', loadComponent: () => import('./modules/hr/performance/review-cycles.component').then((m) => m.ReviewCyclesComponent) },
              { path: 'hr/review-cycles/templates', loadComponent: () => import('./modules/hr/performance/review-templates.component').then((m) => m.ReviewTemplatesComponent) },
              { path: 'hr/calibration', loadComponent: () => import('./modules/hr/performance/calibration.component').then((m) => m.CalibrationComponent) },
            ],
          },

          // Recruitment — requires Recruitment.View
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'Recruitment.View' },
            children: [
              { path: 'hr/recruitment/dashboard', loadComponent: () => import('./modules/hr/recruitment/recruitment-dashboard.component').then((m) => m.RecruitmentDashboardComponent) },
              { path: 'hr/recruitment', loadComponent: () => import('./modules/hr/recruitment/recruitment.component').then((m) => m.RecruitmentComponent) },
              { path: 'hr/recruitment/:id', loadComponent: () => import('./modules/hr/recruitment/job-posting-detail.component').then((m) => m.JobPostingDetailComponent) },
            ],
          },

          // Employee cases — requires EmployeeCase.View
          {
            path: '',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'EmployeeCase.View' },
            children: [
              { path: 'hr/employee-cases', loadComponent: () => import('./modules/hr/employee-cases/employee-cases.component').then((m) => m.EmployeeCasesComponent) },
            ],
          },
        ],
      }, // end HR

      // ── PAYROLL module ────────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'PAYROLL', requiresPermission: 'Payroll.View' },
        children: [
          {
            path: 'payroll/payslips',
            loadComponent: () =>
              import('./modules/payroll/payslips/payslips-admin.component').then((m) => m.PayslipsAdminComponent),
          },
          {
            path: 'payroll/compensation',
            loadComponent: () =>
              import('./modules/payroll/compensation/compensation-overview.component').then((m) => m.CompensationOverviewComponent),
          },
          {
            path: 'payroll/analytics',
            redirectTo: '/payroll/reports',
            pathMatch: 'full',
          },
          {
            path: 'payroll/dashboard',
            loadComponent: () =>
              import('./modules/payroll/dashboard/payroll-dashboard.component').then((m) => m.PayrollDashboardComponent),
          },
          {
            path: 'payroll/salary-structures',
            loadComponent: () =>
              import('./modules/payroll/salary-structures/salary-structures.component').then((m) => m.SalaryStructuresComponent),
          },
          {
            path: 'payroll/salary-revisions',
            loadComponent: () =>
              import('./modules/payroll/salary-revisions/salary-revisions.component').then((m) => m.SalaryRevisionsComponent),
          },
          {
            path: 'payroll/salary-structures/new',
            loadComponent: () =>
              import('./modules/payroll/salary-structures/salary-structure-form.component').then((m) => m.SalaryStructureFormComponent),
          },
          {
            path: 'payroll/salary-structures/:employeeId/edit',
            loadComponent: () =>
              import('./modules/payroll/salary-structures/salary-structure-form.component').then((m) => m.SalaryStructureFormComponent),
          },
          {
            path: 'payroll/tax-slabs',
            loadComponent: () => import('./modules/payroll/tax-slabs/tax-slabs.component').then((m) => m.TaxSlabsComponent),
          },
          {
            path: 'payroll/professional-tax-slabs',
            loadComponent: () =>
              import('./modules/payroll/professional-tax-slabs/professional-tax-slabs.component').then((m) => m.ProfessionalTaxSlabsComponent),
          },
          {
            path: 'payroll/tax-declarations',
            loadComponent: () =>
              import('./modules/payroll/tax-declarations/tax-declarations.component').then((m) => m.TaxDeclarationsComponent),
          },
          {
            path: 'payroll/tax-declarations/:id',
            loadComponent: () =>
              import('./modules/payroll/tax-declarations/tax-declaration-detail.component').then((m) => m.TaxDeclarationDetailComponent),
          },
          {
            path: 'payroll/tax-declaration-windows',
            loadComponent: () =>
              import('./modules/payroll/tax-declaration-windows/tax-declaration-windows.component').then((m) => m.TaxDeclarationWindowsComponent),
          },
          {
            path: 'payroll/proof-upload-windows',
            loadComponent: () =>
              import('./modules/payroll/proof-upload-windows/proof-upload-windows.component').then((m) => m.ProofUploadWindowsComponent),
          },
          {
            path: 'payroll/prior-employer-incomes',
            loadComponent: () =>
              import('./modules/payroll/prior-employer-incomes/prior-employer-incomes.component').then((m) => m.PriorEmployerIncomesComponent),
          },
          {
            path: 'payroll/compliance-exports',
            loadComponent: () =>
              import('./modules/payroll/compliance-exports/compliance-exports.component').then((m) => m.ComplianceExportsComponent),
          },
          {
            path: 'payroll/runs',
            loadComponent: () => import('./modules/payroll/runs/payroll-runs.component').then((m) => m.PayrollRunsComponent),
          },
          {
            path: 'payroll/runs/new',
            loadComponent: () => import('./modules/payroll/runs/payroll-run-form.component').then((m) => m.PayrollRunFormComponent),
          },
          {
            path: 'payroll/runs/:id',
            loadComponent: () =>
              import('./modules/payroll/runs/payroll-run-detail.component').then((m) => m.PayrollRunDetailComponent),
          },
          {
            path: 'payroll/loans',
            loadComponent: () => import('./modules/payroll/loans/loans.component').then((m) => m.LoansComponent),
          },
          {
            path: 'payroll/loans/:id',
            loadComponent: () => import('./modules/payroll/loans/loan-detail.component').then((m) => m.LoanDetailComponent),
          },
          {
            path: 'payroll/lop',
            loadComponent: () => import('./modules/payroll/lop/lop-management.component').then((m) => m.LopManagementComponent),
          },
          {
            path: 'payroll/reimbursements',
            loadComponent: () => import('./modules/payroll/reimbursements/reimbursements.component').then((m) => m.ReimbursementsComponent),
          },
          {
            path: 'payroll/bonuses',
            loadComponent: () => import('./modules/payroll/bonuses/bonuses.component').then((m) => m.BonusesComponent),
          },
          {
            path: 'payroll/gratuity',
            loadComponent: () =>
              import('./modules/payroll/gratuity/gratuity-liability.component').then((m) => m.GratuityLiabilityComponent),
          },
          {
            path: 'payroll/final-settlement',
            loadComponent: () =>
              import('./modules/payroll/final-settlement/final-settlement.component').then((m) => m.FinalSettlementComponent),
          },
          {
            path: 'payroll/reports',
            loadComponent: () =>
              import('./modules/payroll/payroll-reports.component').then((m) => m.PayrollReportsComponent),
          },
        ],
      }, // end PAYROLL

      // ── BENEFITS module ───────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'BENEFITS', requiresPermission: 'Pf.View' },
        children: [
          {
            path: 'payroll/benefits/dashboard',
            loadComponent: () => import('./modules/payroll/benefits/benefits-dashboard.component').then((m) => m.BenefitsDashboardComponent),
          },
          {
            path: 'payroll/benefits',
            loadComponent: () => import('./modules/payroll/benefits/pf-profiles.component').then((m) => m.PfProfilesComponent),
          },
          {
            path: 'payroll/benefits/new',
            loadComponent: () => import('./modules/payroll/benefits/pf-profile-form.component').then((m) => m.PfProfileFormComponent),
          },
          {
            path: 'payroll/esi',
            loadComponent: () => import('./modules/payroll/benefits/esi-profiles.component').then((m) => m.EsiProfilesComponent),
          },
          {
            path: 'payroll/esi/new',
            loadComponent: () => import('./modules/payroll/benefits/esi-profile-form.component').then((m) => m.EsiProfileFormComponent),
          },
          {
            path: 'payroll/insurance-plans/enrollments',
            loadComponent: () =>
              import('./modules/payroll/benefits/insurance-enrollments.component').then((m) => m.InsuranceEnrollmentsComponent),
          },
          {
            path: 'payroll/insurance-plans',
            loadComponent: () => import('./modules/payroll/benefits/insurance-plans.component').then((m) => m.InsurancePlansComponent),
          },
          {
            path: 'payroll/insurance-plans/new',
            loadComponent: () =>
              import('./modules/payroll/benefits/insurance-plan-form.component').then((m) => m.InsurancePlanFormComponent),
          },
        ],
      }, // end BENEFITS

      // ── CRM module ────────────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'CRM', requiresPermission: 'Lead.View' },
        children: [
          {
            path: 'crm/reports',
            loadComponent: () => import('./modules/crm/crm-reports.component').then((m) => m.CrmReportsComponent),
          },
          {
            path: 'crm/dashboard',
            loadComponent: () => import('./modules/crm/dashboard/crm-dashboard.component').then((m) => m.CrmDashboardComponent),
          },
          {
            path: 'crm/leads',
            loadComponent: () => import('./modules/crm/leads/leads.component').then((m) => m.LeadsComponent),
          },
          {
            path: 'crm/leads/new',
            loadComponent: () => import('./modules/crm/leads/lead-form.component').then((m) => m.LeadFormComponent),
          },
          {
            path: 'crm/leads/:id',
            loadComponent: () => import('./modules/crm/leads/lead-detail.component').then((m) => m.LeadDetailComponent),
          },
          {
            path: 'crm/leads/:id/edit',
            loadComponent: () => import('./modules/crm/leads/lead-edit-form.component').then((m) => m.LeadEditFormComponent),
          },
          {
            path: 'crm/leads/:id/convert',
            loadComponent: () => import('./modules/crm/leads/convert-lead.component').then((m) => m.ConvertLeadComponent),
          },
          {
            path: 'crm/contacts',
            loadComponent: () => import('./modules/crm/contacts/contacts.component').then((m) => m.ContactsComponent),
          },
          {
            path: 'crm/contacts/new',
            loadComponent: () => import('./modules/crm/contacts/contact-form.component').then((m) => m.ContactFormComponent),
          },
          {
            path: 'crm/contacts/:id/edit',
            loadComponent: () =>
              import('./modules/crm/contacts/contact-edit-form.component').then((m) => m.ContactEditFormComponent),
          },
          {
            path: 'crm/contacts/:id',
            loadComponent: () =>
              import('./modules/crm/contacts/contact-detail.component').then((m) => m.ContactDetailComponent),
          },
          {
            path: 'crm/opportunities',
            loadComponent: () => import('./modules/crm/opportunities/opportunities.component').then((m) => m.OpportunitiesComponent),
          },
          {
            path: 'crm/opportunities/new',
            loadComponent: () =>
              import('./modules/crm/opportunities/opportunity-form.component').then((m) => m.OpportunityFormComponent),
          },
          {
            path: 'crm/opportunities/:id',
            loadComponent: () =>
              import('./modules/crm/opportunities/opportunity-detail.component').then((m) => m.OpportunityDetailComponent),
          },
          {
            path: 'crm/opportunities/:id/edit',
            loadComponent: () =>
              import('./modules/crm/opportunities/opportunity-edit-form.component').then((m) => m.OpportunityEditFormComponent),
          },
          {
            path: 'crm/activities',
            loadComponent: () => import('./modules/crm/activities/activities.component').then((m) => m.ActivitiesComponent),
          },
          {
            path: 'crm/goals',
            loadComponent: () => import('./modules/crm/goals/crm-goals.component').then((m) => m.CrmGoalsComponent),
          },
          {
            path: 'crm/sequences',
            loadComponent: () => import('./modules/crm/sequences/crm-sequences.component').then((m) => m.CrmSequencesComponent),
          },
          {
            path: 'crm/pipeline',
            loadComponent: () => import('./modules/crm/crm-pipeline.component').then((m) => m.CrmPipelineComponent),
          },
          {
            path: 'crm/inbox',
            loadComponent: () => import('./modules/crm/inbox/crm-inbox.component').then((m) => m.CrmInboxComponent),
          },
          {
            path: 'crm/inbox/reports',
            loadComponent: () => import('./modules/crm/inbox/crm-inbox-reports.component').then((m) => m.CrmInboxReportsComponent),
          },
          {
            path: 'crm/inbox/settings',
            loadComponent: () => import('./modules/crm/inbox/inbox-settings.component').then((m) => m.InboxSettingsComponent),
          },
          {
            path: 'crm/inbox/whatsapp-templates',
            loadComponent: () => import('./modules/crm/inbox/whatsapp-templates.component').then((m) => m.WhatsAppTemplatesComponent),
          },
          {
            path: 'crm/broadcast',
            loadComponent: () => import('./modules/crm/broadcast/broadcast.component').then((m) => m.BroadcastComponent),
          },
          {
            path: 'crm/automation/whatsapp',
            loadComponent: () => import('./modules/crm/automation/whatsapp-flows.component').then((m) => m.WhatsappFlowsComponent),
          },
          {
            path: 'crm/automation/whatsapp/:id',
            loadComponent: () => import('./modules/crm/automation/whatsapp-flow-editor.component').then((m) => m.WhatsappFlowEditorComponent),
          },
          {
            path: 'crm/automation/instagram',
            loadComponent: () => import('./modules/crm/automation/instagram-flows.component').then((m) => m.InstagramFlowsComponent),
          },
          {
            path: 'crm/automation/instagram/:id',
            loadComponent: () => import('./modules/crm/automation/instagram-flow-editor.component').then((m) => m.InstagramFlowEditorComponent),
          },
          {
            path: 'crm/automation/ai-calls',
            loadComponent: () => import('./modules/crm/automation/ai-call-agents.component').then((m) => m.AiCallAgentsComponent),
          },
          {
            path: 'crm/automation/ai-calls/:id',
            loadComponent: () => import('./modules/crm/automation/ai-call-agent-editor.component').then((m) => m.AiCallAgentEditorComponent),
          },
        ],
      }, // end CRM

      // ── INVENTORY module ──────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'INVENTORY', requiresPermission: 'Inventory.View' },
        children: [
          {
            path: 'inventory/dashboard',
            loadComponent: () => import('./modules/inventory/inventory-dashboard.component').then((m) => m.InventoryDashboardComponent),
          },
          {
            path: 'inventory/products',
            loadComponent: () => import('./modules/inventory/inventory.component').then((m) => m.InventoryComponent),
          },
          {
            path: 'inventory/products/:id',
            loadComponent: () => import('./modules/inventory/inventory-product-detail.component').then((m) => m.InventoryProductDetailComponent),
          },
          {
            path: 'inventory/categories',
            loadComponent: () => import('./modules/inventory/inventory-categories.component').then((m) => m.InventoryCategoriesComponent),
          },
          {
            path: 'inventory/reorder',
            loadComponent: () => import('./modules/inventory/inventory-reorder.component').then((m) => m.InventoryReorderComponent),
          },
          {
            path: 'inventory/batch-adjust',
            loadComponent: () => import('./modules/inventory/inventory-batch-adjust.component').then((m) => m.InventoryBatchAdjustComponent),
          },
          {
            path: 'inventory/reports',
            loadComponent: () => import('./modules/inventory/inventory-reports.component').then((m) => m.InventoryReportsComponent),
          },
          {
            path: 'inventory/import',
            loadComponent: () => import('./modules/inventory/inventory-import.component').then((m) => m.InventoryImportComponent),
          },
          {
            path: 'inventory/transfers',
            loadComponent: () => import('./modules/inventory/inventory-transfers.component').then((m) => m.InventoryTransfersComponent),
          },
          {
            path: 'inventory/cycle-count',
            loadComponent: () => import('./modules/inventory/inventory-cycle-count.component').then((m) => m.InventoryCycleCountComponent),
          },
          {
            path: 'inventory/supplier-prices',
            loadComponent: () => import('./modules/inventory/inventory-supplier-prices.component').then((m) => m.InventorySupplierPricesComponent),
          },
          {
            path: 'inventory/adj-approvals',
            loadComponent: () => import('./modules/inventory/inventory-adj-approvals.component').then((m) => m.InventoryAdjApprovalsComponent),
          },
          {
            path: 'inventory/warehouses',
            loadComponent: () => import('./modules/inventory/inventory-warehouses.component').then((m) => m.InventoryWarehousesComponent),
          },
          {
            path: 'inventory/valuation',
            loadComponent: () => import('./modules/inventory/inventory-valuation.component').then((m) => m.InventoryValuationComponent),
          },
          {
            path: 'inventory/lots',
            loadComponent: () => import('./modules/inventory/inventory-stock-lots.component').then((m) => m.InventoryStockLotsComponent),
          },
          {
            path: 'inventory/variants',
            loadComponent: () => import('./modules/inventory/inventory-variants.component').then((m) => m.InventoryVariantsComponent),
          },
          {
            path: 'inventory/items',
            loadComponent: () => import('./modules/inventory/stock-items.component').then((m) => m.StockItemsComponent),
          },
          {
            path: 'inventory/movements',
            loadComponent: () => import('./modules/inventory/stock-movements.component').then((m) => m.StockMovementsComponent),
          },
        ],
      }, // end INVENTORY

      // ── PURCHASING module ─────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'PURCHASING', requiresPermission: 'Purchasing.View' },
        children: [
          {
            path: 'purchasing/dashboard',
            loadComponent: () => import('./modules/purchasing/purchasing-dashboard.component').then((m) => m.PurchasingDashboardComponent),
          },
          {
            path: 'purchasing/suppliers',
            loadComponent: () => import('./modules/purchasing/purchasing-suppliers.component').then((m) => m.PurchasingSuppliersComponent),
          },
          {
            path: 'purchasing/orders',
            loadComponent: () => import('./modules/purchasing/purchasing-orders.component').then((m) => m.PurchasingOrdersComponent),
          },
          {
            path: 'purchasing/reports',
            loadComponent: () => import('./modules/purchasing/purchasing-reports.component').then((m) => m.PurchasingReportsComponent),
          },
          {
            path: 'purchasing/invoices',
            loadComponent: () => import('./modules/purchasing/purchasing-invoices.component').then((m) => m.PurchasingInvoicesComponent),
          },
          {
            path: 'purchasing/rfqs',
            loadComponent: () => import('./modules/purchasing/purchasing-rfq.component').then((m) => m.PurchasingRfqComponent),
          },
          {
            path: 'purchasing/grn',
            loadComponent: () => import('./modules/purchasing/purchasing-grn.component').then((m) => m.PurchasingGrnComponent),
          },
          {
            path: 'purchasing/debit-notes',
            loadComponent: () => import('./modules/purchasing/purchasing-debit-notes.component').then((m) => m.PurchasingDebitNotesComponent),
          },
          {
            path: 'purchasing/requisitions',
            loadComponent: () => import('./modules/purchasing/purchasing-requisitions.component').then((m) => m.PurchasingRequisitionsComponent),
          },
          {
            path: 'purchasing/orders/:id',
            loadComponent: () => import('./modules/purchasing/purchasing-order-detail.component').then((m) => m.PurchasingOrderDetailComponent),
          },
          {
            path: 'purchasing/payment-schedules',
            loadComponent: () => import('./modules/purchasing/purchasing-payment-schedule.component').then((m) => m.PurchasingPaymentScheduleComponent),
          },
          {
            path: 'purchasing/budgets',
            loadComponent: () => import('./modules/purchasing/purchasing-budget.component').then((m) => m.PurchasingBudgetComponent),
          },
          {
            path: 'purchasing/reorder-alerts',
            loadComponent: () => import('./modules/purchasing/purchasing-reorder-alerts.component').then((m) => m.PurchasingReorderAlertsComponent),
          },
        ],
      }, // end PURCHASING

      // ── SALES module ──────────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'SALES', requiresPermission: 'Sales.View' },
        children: [
          {
            path: 'sales/dashboard',
            loadComponent: () => import('./modules/sales/sales-dashboard.component').then((m) => m.SalesDashboardComponent),
          },
          {
            path: 'sales/orders',
            loadComponent: () => import('./modules/sales/sales-orders.component').then((m) => m.SalesOrdersComponent),
          },
          {
            path: 'sales/customers',
            loadComponent: () => import('./modules/sales/sales-customers.component').then((m) => m.SalesCustomersComponent),
          },
          {
            path: 'sales/reports',
            loadComponent: () => import('./modules/sales/sales-reports.component').then((m) => m.SalesReportsComponent),
          },
          {
            path: 'sales/invoices',
            loadComponent: () => import('./modules/sales/sales-invoices.component').then((m) => m.SalesInvoicesComponent),
          },
          {
            path: 'sales/quotations',
            loadComponent: () => import('./modules/sales/sales-quotations.component').then((m) => m.SalesQuotationsComponent),
          },
          {
            path: 'sales/delivery',
            loadComponent: () => import('./modules/sales/sales-delivery.component').then((m) => m.SalesDeliveryComponent),
          },
          {
            path: 'sales/commissions',
            loadComponent: () => import('./modules/sales/sales-commissions.component').then((m) => m.SalesCommissionsComponent),
          },
          {
            path: 'sales/customer-statement',
            loadComponent: () => import('./modules/sales/sales-customer-statement.component').then((m) => m.SalesCustomerStatementComponent),
          },
          {
            path: 'sales/credit-notes',
            loadComponent: () => import('./modules/sales/sales-credit-notes.component').then((m) => m.SalesCreditNotesComponent),
          },
          {
            path: 'sales/tickets',
            loadComponent: () => import('./modules/sales/sales-support-tickets.component').then((m) => m.SalesSupportTicketsComponent),
          },
          {
            path: 'sales/price-lists',
            loadComponent: () => import('./modules/sales/sales-price-lists.component').then((m) => m.SalesPriceListsComponent),
          },
          {
            path: 'sales/ar-aging',
            loadComponent: () => import('./modules/sales/sales-ar-aging.component').then((m) => m.SalesArAgingComponent),
          },
          {
            path: 'sales/returns',
            loadComponent: () => import('./modules/sales/sales-returns.component').then((m) => m.SalesReturnsComponent),
          },
          {
            path: 'sales/dunning',
            loadComponent: () => import('./modules/sales/sales-dunning.component').then((m) => m.SalesDunningComponent),
          },
        ],
      }, // end SALES

      // ── QUALITY module ────────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'QUALITY', requiresPermission: 'Quality.View' },
        children: [
          {
            path: 'quality/dashboard',
            loadComponent: () => import('./modules/quality/quality-dashboard.component').then((m) => m.QualityDashboardComponent),
          },
          {
            path: 'quality/inspections',
            loadComponent: () => import('./modules/quality/quality-inspections.component').then((m) => m.QualityInspectionsComponent),
          },
          {
            path: 'quality/reports',
            loadComponent: () => import('./modules/quality/quality-reports.component').then((m) => m.QualityReportsComponent),
          },
          {
            path: 'quality/corrective-actions',
            loadComponent: () => import('./modules/quality/quality-corrective-actions.component').then((m) => m.QualityCorrectiveActionsComponent),
          },
          {
            path: 'quality/ncrs',
            loadComponent: () => import('./modules/quality/quality-ncrs.component').then((m) => m.QualityNcrsComponent),
          },
          {
            path: 'quality/documents',
            loadComponent: () => import('./modules/quality/quality-documents.component').then((m) => m.QualityDocumentsComponent),
          },
          {
            path: 'quality/templates',
            loadComponent: () => import('./modules/quality/quality-templates.component').then((m) => m.QualityTemplatesComponent),
          },
          {
            path: 'quality/aql-plans',
            loadComponent: () => import('./modules/quality/quality-aql.component').then((m) => m.QualityAqlComponent),
          },
        ],
      }, // end QUALITY

      // ── FINANCE module ────────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'FINANCE', requiresPermission: 'Finance.View' },
        children: [
          {
            path: 'finance/accounts',
            loadComponent: () => import('./modules/finance/finance-accounts.component').then((m) => m.FinanceAccountsComponent),
          },
          {
            path: 'finance/journal',
            loadComponent: () => import('./modules/finance/finance-journal.component').then((m) => m.FinanceJournalComponent),
          },
          {
            path: 'finance/dashboard',
            loadComponent: () => import('./modules/finance/finance-dashboard.component').then((m) => m.FinanceDashboardComponent),
          },
          {
            path: 'finance/reports',
            loadComponent: () => import('./modules/finance/finance-reports.component').then((m) => m.FinanceReportsComponent),
          },
          {
            path: 'finance/budget',
            loadComponent: () => import('./modules/finance/finance-budget.component').then((m) => m.FinanceBudgetComponent),
          },
          {
            path: 'finance/bank-reconciliation',
            loadComponent: () => import('./modules/finance/finance-bank-reconciliation.component').then((m) => m.FinanceBankReconciliationComponent),
          },
          {
            path: 'finance/gst-returns',
            loadComponent: () => import('./modules/finance/finance-gst-report.component').then((m) => m.FinanceGstReportComponent),
          },
          {
            path: 'finance/expense-claims',
            loadComponent: () => import('./modules/finance/finance-expense-claims.component').then((m) => m.FinanceExpenseClaimsComponent),
          },
          {
            path: 'finance/recurring-journals',
            loadComponent: () => import('./modules/finance/finance-recurring.component').then((m) => m.FinanceRecurringComponent),
          },
          {
            path: 'finance/periods',
            loadComponent: () => import('./modules/finance/finance-periods.component').then((m) => m.FinancePeriodsComponent),
          },
        ],
      }, // end FINANCE

      // ── PRODUCTION module ─────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'PRODUCTION', requiresPermission: 'Production.View' },
        children: [
          {
            path: 'production/dashboard',
            loadComponent: () => import('./modules/production/production-dashboard.component').then((m) => m.ProductionDashboardComponent),
          },
          {
            path: 'production/bom',
            loadComponent: () => import('./modules/production/production-bom.component').then((m) => m.ProductionBomComponent),
          },
          {
            path: 'production/work-orders',
            loadComponent: () => import('./modules/production/production-work-orders.component').then((m) => m.ProductionWorkOrdersComponent),
          },
          {
            path: 'production/gantt',
            loadComponent: () => import('./modules/production/production-gantt.component').then((m) => m.ProductionGanttComponent),
          },
          {
            path: 'production/reports',
            loadComponent: () => import('./modules/production/production-reports.component').then((m) => m.ProductionReportsComponent),
          },
          {
            path: 'production/work-centers',
            loadComponent: () => import('./modules/production/production-work-centers.component').then((m) => m.ProductionWorkCentersComponent),
          },
          {
            path: 'production/capacity',
            loadComponent: () => import('./modules/production/production-capacity.component').then((m) => m.ProductionCapacityComponent),
          },
          {
            path: 'production/mrp',
            loadComponent: () => import('./modules/production/production-mrp.component').then((m) => m.ProductionMrpComponent),
          },
        ],
      }, // end PRODUCTION

      // ── ASSETS module ─────────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'ASSETS', requiresPermission: 'FixedAsset.View' },
        children: [
          {
            path: 'assets',
            loadComponent: () => import('./modules/assets/assets.component').then((m) => m.AssetsComponent),
          },
          {
            path: 'assets/depreciation',
            loadComponent: () => import('./modules/assets/asset-depreciation.component').then((m) => m.AssetDepreciationComponent),
          },
          {
            path: 'assets/dashboard',
            loadComponent: () => import('./modules/assets/assets-dashboard.component').then((m) => m.AssetsDashboardComponent),
          },
          {
            path: 'assets/reports',
            loadComponent: () => import('./modules/assets/asset-reports.component').then((m) => m.AssetReportsComponent),
          },
          {
            path: 'assets/categories',
            loadComponent: () => import('./modules/assets/asset-categories.component').then((m) => m.AssetCategoriesComponent),
          },
          {
            path: 'assets/audits',
            loadComponent: () => import('./modules/assets/asset-audit.component').then((m) => m.AssetAuditComponent),
          },
          {
            path: 'assets/transfers/settings',
            canActivate: [permissionGuard],
            data: { requiresPermission: 'FixedAsset.ApproveTransfer' },
            loadComponent: () => import('./modules/assets/asset-transfer-approval-settings.component').then((m) => m.AssetTransferApprovalSettingsComponent),
          },
          {
            path: 'assets/transfers',
            loadComponent: () => import('./modules/assets/asset-transfer.component').then((m) => m.AssetTransferComponent),
          },
          {
            path: 'assets/:id',
            loadComponent: () => import('./modules/assets/asset-detail.component').then((m) => m.AssetDetailComponent),
          },
        ],
      }, // end ASSETS

      // ── POS module ────────────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'POS', requiresPermission: 'Pos.View' },
        children: [
          {
            path: 'pos/dashboard',
            loadComponent: () => import('./modules/pos/pos-dashboard.component').then((m) => m.PosDashboardComponent),
          },
          {
            path: 'pos/sell',
            loadComponent: () => import('./modules/pos/pos-sell.component').then((m) => m.PosSellComponent),
          },
          {
            path: 'pos/history',
            loadComponent: () => import('./modules/pos/pos-history.component').then((m) => m.PosHistoryComponent),
          },
          {
            path: 'pos/reports',
            loadComponent: () => import('./modules/pos/pos-reports.component').then((m) => m.PosReportsComponent),
          },
          {
            path: 'pos/gst-report',
            loadComponent: () => import('./modules/pos/pos-gst-report.component').then((m) => m.PosGstReportComponent),
          },
          {
            path: 'pos/shift-close',
            loadComponent: () => import('./modules/pos/pos-shift-close.component').then((m) => m.PosShiftCloseComponent),
          },
          {
            path: 'pos/profit-loss',
            loadComponent: () => import('./modules/pos/pos-profit-loss.component').then((m) => m.PosProfitLossComponent),
          },
          {
            path: 'pos/discount-rules',
            loadComponent: () => import('./modules/pos/pos-discount-rules.component').then((m) => m.PosDiscountRulesComponent),
          },
          {
            path: 'pos/settings',
            loadComponent: () => import('./modules/pos/pos-settings.component').then((m) => m.PosSettingsComponent),
          },
        ],
      }, // end POS

      // ── CONTRACTS module ─────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'CONTRACTS', requiresPermission: 'Contract.View' },
        children: [
          {
            path: 'contracts',
            loadComponent: () => import('./modules/contracts/contracts-dashboard.component').then((m) => m.ContractsDashboardComponent),
          },
          {
            path: 'contracts/reports',
            loadComponent: () => import('./modules/contracts/contracts-reports.component').then((m) => m.ContractsReportsComponent),
          },
          {
            path: 'contracts/list',
            loadComponent: () => import('./modules/contracts/contracts.component').then((m) => m.ContractsComponent),
          },
          {
            path: 'contracts/templates',
            loadComponent: () => import('./modules/contracts/contract-templates.component').then((m) => m.ContractTemplatesComponent),
          },
          {
            path: 'contracts/approvals',
            loadComponent: () => import('./modules/contracts/contract-approvals.component').then((m) => m.ContractApprovalsComponent),
          },
          {
            path: 'contracts/approval-settings',
            loadComponent: () => import('./modules/contracts/contract-approval-settings.component').then((m) => m.ContractApprovalSettingsComponent),
          },
          {
            path: 'contracts/clauses',
            loadComponent: () => import('./modules/contracts/contract-clauses.component').then((m) => m.ContractClausesComponent),
          },
          {
            path: 'contracts/bulk',
            loadComponent: () => import('./modules/contracts/contract-bulk.component').then((m) => m.ContractBulkComponent),
          },
          {
            path: 'contracts/:id',
            loadComponent: () => import('./modules/contracts/contract-detail.component').then((m) => m.ContractDetailComponent),
          },
        ],
      }, // end CONTRACTS

      // ── MAINTENANCE module ────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'MAINTENANCE', requiresPermission: 'Maintenance.View' },
        children: [
          {
            path: 'maintenance',
            loadComponent: () => import('./modules/maintenance/maintenance-dashboard.component').then((m) => m.MaintenanceDashboardComponent),
          },
          {
            path: 'maintenance/schedules',
            loadComponent: () => import('./modules/maintenance/maintenance-schedules.component').then((m) => m.MaintenanceSchedulesComponent),
          },
          {
            path: 'maintenance/reports',
            loadComponent: () => import('./modules/maintenance/maintenance-reports.component').then((m) => m.MaintenanceReportsComponent),
          },
          {
            path: 'maintenance/work-orders',
            loadComponent: () => import('./modules/maintenance/maintenance-work-orders.component').then((m) => m.MaintenanceWorkOrdersComponent),
          },
          {
            path: 'maintenance/work-orders/:id',
            loadComponent: () => import('./modules/maintenance/maintenance-work-order-detail.component').then((m) => m.MaintenanceWorkOrderDetailComponent),
          },
          {
            path: 'maintenance/calendar',
            loadComponent: () => import('./modules/maintenance/maintenance-calendar.component').then((m) => m.MaintenanceCalendarComponent),
          },
        ],
      }, // end MAINTENANCE

      // ── SUBSCRIPTIONS module ──────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'SUBSCRIPTIONS', requiresPermission: 'Subscription.View' },
        children: [
          {
            path: 'subscriptions',
            loadComponent: () => import('./modules/subscriptions/subscriptions-dashboard.component').then((m) => m.SubscriptionsDashboardComponent),
          },
          {
            path: 'subscriptions/plans',
            loadComponent: () => import('./modules/subscriptions/subscriptions-plans.component').then((m) => m.SubscriptionsPlansComponent),
          },
          {
            path: 'subscriptions/reports',
            loadComponent: () => import('./modules/subscriptions/subscriptions-reports.component').then((m) => m.SubscriptionsReportsComponent),
          },
          {
            path: 'subscriptions/list',
            loadComponent: () => import('./modules/subscriptions/subscriptions.component').then((m) => m.SubscriptionsComponent),
          },
          {
            path: 'subscriptions/support',
            loadComponent: () => import('./modules/subscriptions/subscriptions-support.component').then((m) => m.SubscriptionsSupportComponent),
          },
          {
            path: 'subscriptions/support/:id',
            loadComponent: () => import('./modules/subscriptions/subscription-ticket-detail.component').then((m) => m.SubscriptionTicketDetailComponent),
          },
          {
            path: 'subscriptions/:id',
            loadComponent: () => import('./modules/subscriptions/subscription-detail.component').then((m) => m.SubscriptionDetailComponent),
          },
        ],
      }, // end SUBSCRIPTIONS

      // ── MARKETING module ─────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'CRM', requiresPermission: 'Lead.Manage' },
        children: [
          {
            path: 'marketing/dashboard',
            loadComponent: () =>
              import('./modules/marketing/marketing-dashboard.component').then((m) => m.MarketingDashboardComponent),
          },
          {
            path: 'marketing/campaigns',
            loadComponent: () =>
              import('./modules/marketing/marketing-campaigns.component').then((m) => m.MarketingCampaignsComponent),
          },
          {
            path: 'marketing/templates',
            loadComponent: () =>
              import('./modules/marketing/marketing-templates.component').then((m) => m.MarketingTemplatesComponent),
          },
          {
            path: 'marketing/campaigns/:id',
            loadComponent: () =>
              import('./modules/marketing/marketing-campaign-detail.component').then((m) => m.MarketingCampaignDetailComponent),
          },
          {
            path: 'marketing/segments',
            loadComponent: () =>
              import('./modules/marketing/marketing-segments.component').then((m) => m.MarketingSegmentsComponent),
          },
          {
            path: 'marketing/analytics',
            loadComponent: () =>
              import('./modules/marketing/marketing-analytics.component').then((m) => m.MarketingAnalyticsComponent),
          },
          {
            path: 'marketing/automations',
            loadComponent: () =>
              import('./modules/marketing/marketing-automations.component').then((m) => m.MarketingAutomationsComponent),
          },
          {
            path: 'marketing/automations/whatsapp',
            loadComponent: () =>
              import('./modules/marketing/marketing-channel-automations.component').then((m) => m.MarketingChannelAutomationsComponent),
            data: { channel: 'WhatsApp' },
          },
          {
            path: 'marketing/automations/facebook',
            loadComponent: () =>
              import('./modules/marketing/marketing-channel-automations.component').then((m) => m.MarketingChannelAutomationsComponent),
            data: { channel: 'FacebookMessenger' },
          },
          {
            path: 'marketing/automations/instagram',
            loadComponent: () =>
              import('./modules/marketing/marketing-channel-automations.component').then((m) => m.MarketingChannelAutomationsComponent),
            data: { channel: 'Instagram' },
          },
          {
            path: 'marketing/automations/ai-call',
            loadComponent: () =>
              import('./modules/marketing/marketing-ai-call-agents.component').then((m) => m.MarketingAiCallAgentsComponent),
          },
          {
            path: 'marketing/automations/whatsapp/:id',
            loadComponent: () =>
              import('./modules/marketing/marketing-flow-editor.component').then((m) => m.MarketingFlowEditorComponent),
            data: { channelSlug: 'whatsapp' },
          },
          {
            path: 'marketing/automations/facebook/:id',
            loadComponent: () =>
              import('./modules/marketing/marketing-flow-editor.component').then((m) => m.MarketingFlowEditorComponent),
            data: { channelSlug: 'facebook' },
          },
          {
            path: 'marketing/automations/instagram/:id',
            loadComponent: () =>
              import('./modules/marketing/marketing-flow-editor.component').then((m) => m.MarketingFlowEditorComponent),
            data: { channelSlug: 'instagram' },
          },
          {
            path: 'marketing/inbox',
            loadComponent: () =>
              import('./modules/crm/inbox/crm-inbox.component').then((m) => m.CrmInboxComponent),
          },
          {
            path: 'marketing/settings/channels',
            loadComponent: () =>
              import('./modules/marketing/marketing-channel-settings.component').then((m) => m.MarketingChannelSettingsComponent),
          },
          {
            path: 'marketing/social-pages',
            loadComponent: () =>
              import('./modules/marketing/marketing-social-pages.component').then((m) => m.MarketingSocialPagesComponent),
          },
          {
            path: 'marketing/scheduler',
            loadComponent: () =>
              import('./modules/marketing/marketing-scheduler.component').then((m) => m.MarketingSchedulerComponent),
          },
          {
            path: 'marketing/ab-testing',
            loadComponent: () =>
              import('./modules/marketing/marketing-ab-testing.component').then((m) => m.MarketingAbTestingComponent),
          },
          {
            path: 'marketing/link-tracker',
            loadComponent: () =>
              import('./modules/marketing/marketing-link-tracker.component').then((m) => m.MarketingLinkTrackerComponent),
          },
          {
            path: 'marketing/roi',
            loadComponent: () =>
              import('./modules/marketing/marketing-roi.component').then((m) => m.MarketingRoiComponent),
          },
          {
            path: 'marketing/contact-import',
            loadComponent: () =>
              import('./modules/marketing/marketing-contact-import.component').then((m) => m.MarketingContactImportComponent),
          },
          {
            path: 'marketing/consent',
            loadComponent: () =>
              import('./modules/marketing/marketing-consent.component').then((m) => m.MarketingConsentComponent),
          },
          {
            path: 'marketing/audience-insights',
            loadComponent: () =>
              import('./modules/marketing/marketing-audience-insights.component').then((m) => m.MarketingAudienceInsightsComponent),
          },
          {
            path: 'marketing/catalog',
            loadComponent: () =>
              import('./modules/marketing/marketing-catalog.component').then((m) => m.MarketingCatalogComponent),
          },
          {
            path: 'marketing/forms',
            loadComponent: () =>
              import('./modules/marketing/marketing-forms.component').then((m) => m.MarketingFormsComponent),
          },
          {
            path: 'marketing/qr-codes',
            loadComponent: () =>
              import('./modules/marketing/marketing-qr-codes.component').then((m) => m.MarketingQrCodesComponent),
          },
        ],
      }, // end MARKETING

      // ── WORKFLOWS module ──────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'WORKFLOWS', requiresPermission: 'Workflow.View' },
        children: [
          {
            path: 'workflows',
            loadComponent: () => import('./modules/workflows/workflows.component').then((m) => m.WorkflowsComponent),
          },
          {
            path: 'workflows/pending',
            loadComponent: () => import('./modules/workflows/workflow-pending.component').then((m) => m.WorkflowPendingComponent),
          },
          {
            path: 'workflows/dashboard',
            loadComponent: () => import('./modules/workflows/workflow-dashboard.component').then((m) => m.WorkflowDashboardComponent),
          },
          {
            path: 'workflows/designer/new',
            loadComponent: () => import('./modules/workflows/workflow-designer.component').then((m) => m.WorkflowDesignerComponent),
          },
          {
            path: 'workflows/designer/:id',
            loadComponent: () => import('./modules/workflows/workflow-designer.component').then((m) => m.WorkflowDesignerComponent),
          },
          {
            path: 'workflows/:id',
            loadComponent: () => import('./modules/workflows/workflow-detail.component').then((m) => m.WorkflowDetailComponent),
          },
        ],
      }, // end WORKFLOWS

      // ── Platform cross-cutting (no module gate) ───────────────────────────
      {
        path: 'scheduled-reports',
        loadComponent: () => import('./modules/scheduled-reports/scheduled-reports.component').then((m) => m.ScheduledReportsComponent),
      },
      {
        path: 'organisation/custom-fields',
        loadComponent: () => import('./modules/custom-fields/custom-fields.component').then((m) => m.CustomFieldsComponent),
      },

      // ── PROJECTS module ───────────────────────────────────────────────────
      {
        path: '',
        canActivate: [moduleGuard, permissionGuard],
        data: { requiresModule: 'PROJECTS', requiresPermission: 'Project.View' },
        children: [
          {
            path: 'projects/dashboard',
            loadComponent: () => import('./modules/projects/projects-dashboard.component').then((m) => m.ProjectsDashboardComponent),
          },
          {
            path: 'projects',
            loadComponent: () => import('./modules/projects/projects.component').then((m) => m.ProjectsComponent),
          },
          {
            path: 'projects/time-tracking',
            loadComponent: () => import('./modules/projects/project-time-tracking.component').then((m) => m.ProjectTimeTrackingComponent),
          },
          {
            path: 'projects/billing-report',
            loadComponent: () => import('./modules/projects/project-billing-report.component').then((m) => m.ProjectBillingReportComponent),
          },
          {
            path: 'projects/resources',
            loadComponent: () => import('./modules/projects/projects-resources.component').then((m) => m.ProjectsResourcesComponent),
          },
          {
            path: 'projects/:id/board',
            loadComponent: () => import('./modules/projects/project-board.component').then((m) => m.ProjectBoardComponent),
          },
          {
            path: 'projects/:id',
            loadComponent: () => import('./modules/projects/project-detail.component').then((m) => m.ProjectDetailComponent),
          },
        ],
      }, // end PROJECTS
    ],
  },
  {
    path: 'sign/:token',
    loadComponent: () => import('./modules/contracts/contract-sign.component').then((m) => m.ContractSignComponent),
  },
  {
    path: 'kiosk/face-attendance',
    canActivate: [authGuard],
    loadComponent: () => import('./modules/hr/attendance/face-kiosk.component').then((m) => m.FaceKioskComponent),
  },
  { path: '**', redirectTo: '' },
];
