import { IconName } from '../../shared/components/icon.component';

export type ModuleTone = 'primary' | 'accent' | 'success' | 'warning';

export interface ModuleNavItem {
  routerLink: string;
  icon: IconName;
  label: string;
}

export interface ModuleDef {
  /** Matches the backend module code checked by [RequireModule], e.g. "HR". */
  code: string;
  title: string;
  icon: IconName;
  tone: ModuleTone;
  /** Where clicking this module's tile/switcher entry navigates. */
  homeRoute: string;
  navItems: ModuleNavItem[];
}

// One entry per module with real, working pages behind it. The org's actual
// entitlements (fetched from the API) decide which of these show up — this list is
// just "what exists to show", not "what this org can see". A module the backend
// grants but that has no UI yet (Tax — calculated automatically during payroll runs,
// no direct screens) is deliberately left out rather than linking to nothing.
export const MODULES: ModuleDef[] = [
  {
    code: 'HR',
    title: 'HR',
    icon: 'users',
    tone: 'primary',
    homeRoute: '/hr/employees',
    navItems: [
      { routerLink: '/hr/employees', icon: 'users', label: 'Employees' },
      { routerLink: '/hr/departments', icon: 'building', label: 'Departments' },
      { routerLink: '/hr/designations', icon: 'briefcase', label: 'Designations' },
      { routerLink: '/hr/attendance', icon: 'clock', label: 'Attendance' },
      { routerLink: '/hr/leave', icon: 'calendar', label: 'Leave' },
      { routerLink: '/hr/holidays', icon: 'calendar', label: 'Holidays' },
      { routerLink: '/my-workspace', icon: 'briefcase', label: 'My Workspace' },
    ],
  },
  {
    code: 'PAYROLL',
    title: 'Payroll',
    icon: 'wallet',
    tone: 'success',
    homeRoute: '/payroll/runs',
    navItems: [
      { routerLink: '/payroll/salary-structures', icon: 'banknote', label: 'Salary Structures' },
      { routerLink: '/payroll/runs', icon: 'wallet', label: 'Payroll Runs' },
    ],
  },
  {
    code: 'BENEFITS',
    title: 'Benefits',
    icon: 'shield',
    tone: 'accent',
    homeRoute: '/payroll/benefits',
    navItems: [{ routerLink: '/payroll/benefits', icon: 'shield', label: 'Benefits (PF)' }],
  },
  {
    code: 'CRM',
    title: 'CRM',
    icon: 'trending-up',
    tone: 'warning',
    homeRoute: '/crm/leads',
    navItems: [
      { routerLink: '/crm/leads', icon: 'user-circle', label: 'Leads' },
      { routerLink: '/crm/contacts', icon: 'users', label: 'Contacts' },
      { routerLink: '/crm/opportunities', icon: 'banknote', label: 'Opportunities' },
    ],
  },
];

export const MODULE_TONE_CLASSES: Record<ModuleTone, string> = {
  primary: 'bg-primary',
  accent: 'bg-accent',
  success: 'bg-success',
  warning: 'bg-warning',
};

export function findModuleForUrl(url: string): ModuleDef | null {
  return MODULES.find((m) => m.navItems.some((item) => url.startsWith(item.routerLink))) ?? null;
}
