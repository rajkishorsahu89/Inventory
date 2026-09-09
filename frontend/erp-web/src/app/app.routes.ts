import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { ShellComponent } from './layout/shell.component';

export const routes: Routes = [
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
        path: 'hr/employees',
        loadComponent: () => import('./modules/hr/employees/employees.component').then((m) => m.EmployeesComponent),
      },
      {
        path: 'my-workspace',
        loadComponent: () => import('./modules/ess/my-workspace.component').then((m) => m.MyWorkspaceComponent),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
