import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { ShellComponent } from './layout/shell.component';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./pages/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'forgot-password',
    loadComponent: () => import('./pages/login/forgot-password.component').then((m) => m.ForgotPasswordComponent),
  },
  {
    path: 'reset-password',
    loadComponent: () => import('./pages/login/reset-password.component').then((m) => m.ResetPasswordComponent),
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadComponent: () => import('./pages/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      {
        path: 'organisations',
        loadComponent: () =>
          import('./pages/organisations/organisations.component').then((m) => m.OrganisationsComponent),
      },
      {
        path: 'organisations/:id',
        loadComponent: () =>
          import('./pages/organisations/organisation-detail.component').then((m) => m.OrganisationDetailComponent),
      },
      {
        path: 'audit-log',
        loadComponent: () => import('./pages/audit-log/audit-log.component').then((m) => m.AuditLogComponent),
      },
      {
        path: 'staff',
        loadComponent: () => import('./pages/staff/staff.component').then((m) => m.StaffComponent),
      },
      {
        path: 'account/change-password',
        loadComponent: () =>
          import('./pages/account/change-password.component').then((m) => m.ChangePasswordComponent),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
