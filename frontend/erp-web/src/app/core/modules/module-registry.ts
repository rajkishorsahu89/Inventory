import { IconName } from '../../shared/components/icon.component';

export type ModuleTone = 'primary' | 'accent' | 'success' | 'warning';

export interface ModuleNavItem {
  routerLink: string;
  icon: IconName;
  label: string;
  /** When set and different from the preceding item's group, renders an eyebrow
   *  section label above this item in the expanded sidebar. */
  group?: string;
  /** Only show this item if the org's active modules include this code — for
   *  items inside a cross-cutting section (like Organization) that link into a
   *  specific paid module's data and would 403 without it. */
  requiresModule?: string;
  /** Rendered indented beneath this item in the sidebar — e.g. Email's own
   *  sub-pages (Communications, Email Queue, ...), each still a real route. */
  children?: ModuleNavItem[];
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
    homeRoute: '/hr/dashboard',
    navItems: [
      { routerLink: '/hr/dashboard', icon: 'home', label: 'Dashboard', group: 'People' },
      { routerLink: '/hr/analytics', icon: 'trending-up', label: 'People Analytics' },
      { routerLink: '/hr/directory', icon: 'grid', label: 'Directory' },
      { routerLink: '/hr/employees', icon: 'users', label: 'Employees' },
      {
        routerLink: '/hr/onboarding', icon: 'check-circle', label: 'Onboarding', group: 'Lifecycle',
        children: [
          { routerLink: '/hr/onboarding/dashboard', icon: 'home', label: 'Dashboard' },
        ],
      },
      { routerLink: '/hr/offboarding', icon: 'x-circle', label: 'Offboarding' },
      { routerLink: '/hr/assets', icon: 'briefcase', label: 'IT Assets', group: 'Development' },
      { routerLink: '/hr/employee-cases', icon: 'alert-circle', label: 'Employee Cases' },
      { routerLink: '/hr/skills', icon: 'star', label: 'Skills' },
      {
        routerLink: '/hr/training', icon: 'book-open', label: 'Training',
        children: [
          { routerLink: '/hr/training/dashboard', icon: 'home', label: 'Dashboard' },
        ],
      },
      { routerLink: '/hr/surveys', icon: 'trending-up', label: 'Surveys' },
      {
        routerLink: '/hr/review-cycles', icon: 'clipboard-list', label: 'Review Cycles',
        children: [
          { routerLink: '/hr/review-cycles/dashboard', icon: 'home', label: 'Dashboard' },
        ],
      },
      {
        routerLink: '/hr/recruitment', icon: 'clipboard-list', label: 'Recruitment',
        children: [
          { routerLink: '/hr/recruitment/dashboard', icon: 'home', label: 'Dashboard' },
        ],
      },
      { routerLink: '/hr/org-chart', icon: 'sitemap', label: 'Org Chart', group: 'Operations' },
      { routerLink: '/hr/timesheet', icon: 'file-text', label: 'Timesheet' },
      {
        routerLink: '/hr/attendance', icon: 'clock', label: 'Attendance',
        children: [
          { routerLink: '/hr/attendance/face-enroll', icon: 'camera', label: 'Face Enrolment' },
          { routerLink: '/hr/attendance/face-kiosk', icon: 'identification', label: 'Face Kiosk' },
        ],
      },
      { routerLink: '/hr/activity', icon: 'activity', label: 'Activity Monitor' },
      {
        routerLink: '/hr/leave', icon: 'calendar', label: 'Leave',
        children: [
          { routerLink: '/hr/leave/dashboard', icon: 'home', label: 'Dashboard' },
          { routerLink: '/hr/leave/types', icon: 'file-text', label: 'Leave Types' },
          { routerLink: '/hr/leave/balances', icon: 'bar-chart', label: 'Balances' },
          { routerLink: '/hr/leave/calendar', icon: 'calendar', label: 'Calendar' },
          { routerLink: '/hr/leave/apply', icon: 'plus', label: 'Apply for Leave' },
        ],
      },
      { routerLink: '/hr/holidays', icon: 'calendar', label: 'Holidays' },
      { routerLink: '/hr/shift-rota', icon: 'calendar-days', label: 'Shift Rota' },
      { routerLink: '/hr/geo-fence-zones', icon: 'map-pin', label: 'Geo-fence Zones' },
      { routerLink: '/hr/approvals', icon: 'check-circle', label: 'Approvals' },
      { routerLink: '/hr/calendar', icon: 'calendar', label: 'HR Calendar' },
      { routerLink: '/hr/my-team', icon: 'users', label: 'My Team' },
      { routerLink: '/hr/reports', icon: 'bar-chart', label: 'HR Reports' },
      { routerLink: '/reports', icon: 'trending-up', label: 'Reports' },
      { routerLink: '/my-workspace', icon: 'briefcase', label: 'My Workspace', group: 'Self Service' },
      { routerLink: '/hr/activity/my', icon: 'activity', label: 'My Activity' },
      { routerLink: '/my-tasks', icon: 'clipboard-list', label: 'My Tasks', requiresModule: 'PROJECTS' },
      { routerLink: '/my-leave', icon: 'calendar', label: 'My Leave' },
      { routerLink: '/my-attendance', icon: 'clock', label: 'My Attendance' },
      { routerLink: '/my-performance', icon: 'trending-up', label: 'My Performance' },
      { routerLink: '/my-documents', icon: 'file-text', label: 'My Documents' },
      { routerLink: '/my-payslips', icon: 'banknote', label: 'My Payslips', requiresModule: 'PAYROLL' },
      { routerLink: '/my-loans', icon: 'banknote', label: 'My Loans', requiresModule: 'PAYROLL' },
      { routerLink: '/my-insurance', icon: 'shield-check', label: 'My Insurance', requiresModule: 'BENEFITS' },
      { routerLink: '/my-reimbursements', icon: 'banknote', label: 'My Reimbursements', requiresModule: 'PAYROLL' },
      { routerLink: '/my-tax-declaration', icon: 'shield-check', label: 'My Tax Declaration', requiresModule: 'PAYROLL' },
      { routerLink: '/my-training', icon: 'book-open', label: 'My Training' },
      { routerLink: '/my-dependents', icon: 'users', label: 'My Dependents' },
      { routerLink: '/my-nominations', icon: 'award', label: 'PF / Gratuity Nominations' },
      { routerLink: '/my-cases', icon: 'alert-circle', label: 'Raise a Concern' },
    ],
  },
  {
    code: 'PAYROLL',
    title: 'Payroll',
    icon: 'wallet',
    tone: 'success',
    homeRoute: '/payroll/dashboard',
    navItems: [
      { routerLink: '/payroll/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/payroll/payslips', icon: 'file-text', label: 'Payslip Explorer' },
      { routerLink: '/payroll/compensation', icon: 'banknote', label: 'Compensation', group: 'Compensation' },
      { routerLink: '/payroll/salary-structures', icon: 'banknote', label: 'Salary Structures' },
      { routerLink: '/payroll/salary-revisions', icon: 'trending-up', label: 'Salary Revisions' },
      { routerLink: '/payroll/tax-slabs', icon: 'clipboard-list', label: 'Tax Slabs', group: 'Compliance' },
      { routerLink: '/payroll/professional-tax-slabs', icon: 'file-text', label: 'Professional Tax Slabs' },
      { routerLink: '/payroll/tax-declarations', icon: 'shield-check', label: 'Tax Declarations' },
      { routerLink: '/payroll/tax-declaration-windows', icon: 'calendar', label: 'Declaration Windows' },
      { routerLink: '/payroll/proof-upload-windows', icon: 'upload', label: 'Proof Upload Windows' },
      { routerLink: '/payroll/prior-employer-incomes', icon: 'archive', label: 'Prior Employer Incomes' },
      { routerLink: '/payroll/compliance-exports', icon: 'download', label: 'Compliance Exports' },
      { routerLink: '/payroll/runs', icon: 'wallet', label: 'Payroll Runs', group: 'Payroll' },
      { routerLink: '/payroll/loans', icon: 'briefcase', label: 'Loans' },
      { routerLink: '/payroll/lop', icon: 'clock', label: 'LOP Management' },
      { routerLink: '/payroll/reimbursements', icon: 'inbox', label: 'Reimbursements' },
      { routerLink: '/payroll/bonuses', icon: 'star', label: 'Bonuses' },
      { routerLink: '/payroll/gratuity', icon: 'award', label: 'Gratuity Liability' },
      { routerLink: '/payroll/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'BENEFITS',
    title: 'Benefits',
    icon: 'shield',
    tone: 'accent',
    homeRoute: '/payroll/benefits/dashboard',
    navItems: [
      { routerLink: '/payroll/benefits/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/payroll/benefits', icon: 'shield', label: 'Benefits (PF)', group: 'Plans' },
      { routerLink: '/payroll/esi', icon: 'shield', label: 'Benefits (ESI)' },
      { routerLink: '/payroll/insurance-plans', icon: 'shield-check', label: 'Insurance Plans' },
      { routerLink: '/payroll/insurance-plans/enrollments', icon: 'users', label: 'Insurance Enrollments' },
    ],
  },
  {
    code: 'CRM',
    title: 'CRM',
    icon: 'trending-up',
    tone: 'warning',
    homeRoute: '/crm/dashboard',
    navItems: [
      { routerLink: '/crm/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/crm/inbox', icon: 'inbox', label: 'Inbox' },
      { routerLink: '/crm/inbox/whatsapp-templates', icon: 'file-text', label: 'WA Templates' },
      { routerLink: '/crm/reports', icon: 'file-text', label: 'Reports' },
      { routerLink: '/crm/pipeline', icon: 'target', label: 'Pipeline', group: 'Pipeline' },
      { routerLink: '/crm/leads', icon: 'user-circle', label: 'Leads' },
      { routerLink: '/crm/contacts', icon: 'users', label: 'Contacts' },
      { routerLink: '/crm/opportunities', icon: 'banknote', label: 'Opportunities' },
      { routerLink: '/crm/activities', icon: 'clipboard-list', label: 'Activities', group: 'Activity' },
      { routerLink: '/crm/goals', icon: 'flag', label: 'Sales Goals' },
      { routerLink: '/crm/sequences', icon: 'mail-open', label: 'Sequences' },
      { routerLink: '/crm/automation/whatsapp', icon: 'chat-bubble-left-right', label: 'WA Automation', group: 'Automation' },
      { routerLink: '/crm/automation/instagram', icon: 'camera', label: 'IG Automation' },
      { routerLink: '/crm/automation/ai-calls', icon: 'microphone', label: 'AI Call Agents' },
    ],
  },
  {
    code: 'PROJECTS',
    title: 'Projects',
    icon: 'briefcase',
    tone: 'accent',
    homeRoute: '/projects/dashboard',
    navItems: [
      { routerLink: '/projects/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/projects', icon: 'briefcase', label: 'All Projects', group: 'Work' },
      { routerLink: '/projects/time-tracking', icon: 'clock', label: 'Time Tracking' },
      { routerLink: '/projects/billing-report', icon: 'bar-chart', label: 'Billing Report' },
    ],
  },
  {
    code: 'INVENTORY',
    title: 'Inventory',
    icon: 'package',
    tone: 'success',
    homeRoute: '/inventory/dashboard',
    navItems: [
      { routerLink: '/inventory/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/inventory/products', icon: 'package', label: 'Products' },
      { routerLink: '/inventory/categories', icon: 'grid', label: 'Categories' },
      { routerLink: '/inventory/reorder', icon: 'alert-circle', label: 'Reorder Suggestions', group: 'Operations' },
      { routerLink: '/inventory/batch-adjust', icon: 'refresh', label: 'Batch Adjust' },
      { routerLink: '/inventory/import', icon: 'arrow-up', label: 'Import Products' },
      { routerLink: '/inventory/transfers', icon: 'arrow-right', label: 'Stock Transfers' },
      { routerLink: '/inventory/cycle-count', icon: 'clipboard-check', label: 'Cycle Count' },
      { routerLink: '/inventory/supplier-prices', icon: 'tag', label: 'Supplier Prices' },
      { routerLink: '/inventory/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'PURCHASING',
    title: 'Purchasing',
    icon: 'shopping-cart',
    tone: 'accent',
    homeRoute: '/purchasing/dashboard',
    navItems: [
      { routerLink: '/purchasing/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/purchasing/suppliers', icon: 'building', label: 'Suppliers' },
      { routerLink: '/purchasing/orders', icon: 'shopping-cart', label: 'Purchase Orders', group: 'Procurement' },
      { routerLink: '/purchasing/invoices', icon: 'file-text', label: 'Supplier Invoices' },
      { routerLink: '/purchasing/rfqs', icon: 'clipboard-list', label: 'RFQs' },
      { routerLink: '/purchasing/grn', icon: 'truck', label: 'GRN' },
      { routerLink: '/purchasing/debit-notes', icon: 'file-minus', label: 'Debit Notes' },
      { routerLink: '/purchasing/requisitions', icon: 'clipboard-check', label: 'Requisitions' },
      { routerLink: '/purchasing/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'SALES',
    title: 'Sales',
    icon: 'trending-up',
    tone: 'success',
    homeRoute: '/sales/dashboard',
    navItems: [
      { routerLink: '/sales/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/sales/customers', icon: 'users', label: 'Customers' },
      { routerLink: '/sales/orders', icon: 'file-text', label: 'Sales Orders', group: 'Orders' },
      { routerLink: '/sales/quotations', icon: 'file-text', label: 'Quotations' },
      { routerLink: '/sales/invoices', icon: 'banknote', label: 'Customer Invoices' },
      { routerLink: '/sales/delivery', icon: 'truck', label: 'Delivery & Dispatch', group: 'Fulfillment' },
      { routerLink: '/sales/commissions', icon: 'percent', label: 'Commissions', group: 'Finance' },
      { routerLink: '/sales/customer-statement', icon: 'file-text', label: 'Customer Statement' },
      { routerLink: '/sales/credit-notes', icon: 'file-minus', label: 'Credit Notes' },
      { routerLink: '/sales/tickets', icon: 'alert-circle', label: 'Support Tickets', group: 'Support' },
      { routerLink: '/sales/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'QUALITY',
    title: 'Quality',
    icon: 'check-circle',
    tone: 'primary',
    homeRoute: '/quality/dashboard',
    navItems: [
      { routerLink: '/quality/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/quality/inspections', icon: 'check-circle', label: 'Inspections' },
      { routerLink: '/quality/corrective-actions', icon: 'alert-circle', label: 'Corrective Actions' },
      { routerLink: '/quality/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'FINANCE',
    title: 'Finance',
    icon: 'wallet',
    tone: 'success',
    homeRoute: '/finance/dashboard',
    navItems: [
      { routerLink: '/finance/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/finance/accounts', icon: 'wallet', label: 'Chart of Accounts', group: 'Accounting' },
      { routerLink: '/finance/journal', icon: 'file-text', label: 'Journal Entries' },
      { routerLink: '/finance/budget', icon: 'target', label: 'Budget vs Actual' },
      { routerLink: '/finance/bank-reconciliation', icon: 'banknote', label: 'Bank Reconciliation' },
      { routerLink: '/finance/gst-returns', icon: 'percent', label: 'GST Returns', group: 'Tax' },
      { routerLink: '/finance/expense-claims', icon: 'file-text', label: 'Expense Claims' },
      { routerLink: '/finance/recurring-journals', icon: 'refresh', label: 'Recurring Journals' },
      { routerLink: '/finance/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'PRODUCTION',
    title: 'Manufacturing',
    icon: 'settings',
    tone: 'accent',
    homeRoute: '/production/dashboard',
    navItems: [
      { routerLink: '/production/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/production/bom', icon: 'clipboard-list', label: 'Bills of Materials', group: 'Manufacturing' },
      { routerLink: '/production/work-orders', icon: 'settings', label: 'Work Orders' },
      { routerLink: '/production/gantt', icon: 'calendar', label: 'Gantt Schedule' },
      { routerLink: '/production/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'POS',
    title: 'Point of Sale',
    icon: 'shopping-cart',
    tone: 'success',
    homeRoute: '/pos/dashboard',
    navItems: [
      { routerLink: '/pos/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/pos/sell', icon: 'shopping-cart', label: 'New Sale', group: 'Terminal' },
      { routerLink: '/pos/history', icon: 'clock', label: 'Sales History' },
      { routerLink: '/pos/reports', icon: 'bar-chart', label: 'Reports', group: 'Analytics' },
      { routerLink: '/pos/gst-report', icon: 'file-text', label: 'GST Summary' },
      { routerLink: '/pos/shift-close', icon: 'calendar', label: 'Shift Close' },
      { routerLink: '/pos/profit-loss', icon: 'trending-up', label: 'Profit & Loss' },
    ],
  },
  {
    code: 'ASSETS',
    title: 'Asset Management',
    icon: 'briefcase',
    tone: 'warning',
    homeRoute: '/assets/dashboard',
    navItems: [
      { routerLink: '/assets/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/assets', icon: 'briefcase', label: 'Assets' },
      { routerLink: '/assets/depreciation', icon: 'trending-up', label: 'Depreciation' },
      { routerLink: '/assets/reports', icon: 'file-text', label: 'Reports', group: 'Reports' },
      { routerLink: '/assets/categories', icon: 'tag', label: 'Categories', group: 'Setup' },
    ],
  },
  {
    code: 'CONTRACTS',
    title: 'Contracts',
    icon: 'file-text',
    tone: 'accent',
    homeRoute: '/contracts',
    navItems: [
      { routerLink: '/contracts', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/contracts/list', icon: 'file-text', label: 'All Contracts', group: 'Contracts' },
      { routerLink: '/contracts/templates', icon: 'clipboard-list', label: 'Templates', group: 'Contracts' },
      { routerLink: '/contracts/reports', icon: 'bar-chart', label: 'Reports', group: 'Reports' },
      { routerLink: '/contracts/approvals', icon: 'check-circle', label: 'Approvals', group: 'Workflow' },
      { routerLink: '/contracts/approval-settings', icon: 'settings', label: 'Approval Settings', group: 'Workflow' },
    ],
  },
  {
    code: 'MAINTENANCE',
    title: 'Maintenance',
    icon: 'settings',
    tone: 'warning',
    homeRoute: '/maintenance',
    navItems: [
      { routerLink: '/maintenance', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/maintenance/schedules', icon: 'calendar', label: 'Schedules', group: 'Maintenance' },
      { routerLink: '/maintenance/work-orders', icon: 'clipboard-list', label: 'Work Orders' },
      { routerLink: '/maintenance/calendar', icon: 'calendar', label: 'Calendar' },
      { routerLink: '/maintenance/reports', icon: 'bar-chart', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'INVENTORY',
    title: 'Inventory',
    icon: 'package',
    tone: 'primary',
    homeRoute: '/inventory',
    navItems: [
      { routerLink: '/inventory', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/inventory/items', icon: 'box', label: 'Stock Items', group: 'Stock' },
      { routerLink: '/inventory/movements', icon: 'activity', label: 'Movements' },
    ],
  },
  {
    code: 'SUBSCRIPTIONS',
    title: 'Subscriptions',
    icon: 'refresh',
    tone: 'success',
    homeRoute: '/subscriptions',
    navItems: [
      { routerLink: '/subscriptions', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/subscriptions/plans', icon: 'tag', label: 'Plans', group: 'Setup' },
      { routerLink: '/subscriptions/list', icon: 'users', label: 'Subscribers', group: 'Billing' },
      { routerLink: '/subscriptions/reports', icon: 'bar-chart', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'WORKFLOWS',
    title: 'Workflows',
    icon: 'check-circle',
    tone: 'primary',
    homeRoute: '/workflows',
    navItems: [
      { routerLink: '/workflows', icon: 'home', label: 'Definitions', group: 'Overview' },
      { routerLink: '/workflows/pending', icon: 'alert-circle', label: 'Pending Approvals' },
    ],
  },
];

// Cross-cutting org administration — Users, Departments, Designations, Branches, Holidays.
// Unlike MODULES, this isn't gated by plan entitlement (every org can manage its
// own users), so it's kept out of the MODULES array the switcher filters against
// and is instead always shown — see shell.component.ts. Items that point into a
// specific paid module's data (Department/Designation/Holiday live under HR) use
// requiresModule so they don't show as dead links for an org without that module.
export const ORGANIZATION_SECTION: ModuleDef = {
  code: 'ORGANIZATION',
  title: 'Organization',
  icon: 'building',
  tone: 'accent',
  homeRoute: '/team/users',
  navItems: [
    { routerLink: '/organisation/framework', icon: 'settings', label: 'Framework', group: 'Admin' },
    { routerLink: '/team/users', icon: 'users', label: 'Users' },
    { routerLink: '/team/roles', icon: 'shield-check', label: 'Role Permissions' },
    { routerLink: '/organisation/activity-log', icon: 'clock', label: 'Activity Log' },
    { routerLink: '/organisation/audit-log', icon: 'activity', label: 'Audit Log' },
    { routerLink: '/organisation/profile', icon: 'building', label: 'Organisation Profile', group: 'Company' },
    {
      routerLink: '/organisation/billing', icon: 'wallet', label: 'Plan & Billing',
      children: [
        { routerLink: '/organisation/billing', icon: 'home', label: 'Overview' },
        { routerLink: '/organisation/billing/plans', icon: 'sparkle', label: 'Plans' },
        { routerLink: '/organisation/billing/addons', icon: 'grid', label: 'Add-ons' },
        { routerLink: '/organisation/billing/invoices', icon: 'file-text', label: 'Invoices' },
      ],
    },
    { routerLink: '/organisation/announcements', icon: 'bell', label: 'Announcements' },
    { routerLink: '/organisation/documents', icon: 'paperclip', label: 'Company Documents' },
    {
      routerLink: '/organisation/email', icon: 'inbox', label: 'Email', group: 'Communication',
      children: [
        { routerLink: '/organisation/email/communications', icon: 'inbox', label: 'Communications' },
        { routerLink: '/organisation/email/queue', icon: 'refresh', label: 'Email Queue' },
        { routerLink: '/organisation/email/accounts', icon: 'users', label: 'Email Accounts' },
        { routerLink: '/organisation/email/templates', icon: 'file-text', label: 'Email Templates' },
      ],
    },
    { routerLink: '/scheduled-reports', icon: 'calendar', label: 'Scheduled Reports', group: 'Automation' },
    { routerLink: '/organisation/custom-fields', icon: 'settings', label: 'Custom Fields' },
    { routerLink: '/organisation/compliance-profile', icon: 'shield-check', label: 'Compliance Profile', group: 'Settings' },
    { routerLink: '/organisation/ai-settings', icon: 'sparkle', label: 'AI Features' },
    { routerLink: '/organisation/activity-settings', icon: 'laptop', label: 'Activity Monitoring' },
    { routerLink: '/organisation/work-schedule', icon: 'calendar-days', label: 'Work Schedule' },
    { routerLink: '/organisation/biometric-devices', icon: 'shield-check', label: 'Biometric Devices', requiresModule: 'HR' },
    { routerLink: '/hr/departments', icon: 'building', label: 'Departments', requiresModule: 'HR', group: 'HR Config' },
    { routerLink: '/hr/designations', icon: 'briefcase', label: 'Designations', requiresModule: 'HR' },
    { routerLink: '/hr/branches', icon: 'building', label: 'Branches', requiresModule: 'HR' },
    { routerLink: '/hr/shifts', icon: 'clock', label: 'Shifts', requiresModule: 'HR' },
  ],
};

export const MODULE_TONE_CLASSES: Record<ModuleTone, string> = {
  primary: 'bg-primary',
  accent: 'bg-accent',
  success: 'bg-success',
  warning: 'bg-warning',
};

// Tinted (bg + text) variant for tiles that put the tone on an icon chip
// rather than filling the whole shape — softer, matches the Desktop cards.
export const MODULE_TONE_TINT_CLASSES: Record<ModuleTone, string> = {
  primary: 'bg-primary-bg text-primary',
  accent: 'bg-accent-bg text-accent',
  success: 'bg-success-bg text-success',
  warning: 'bg-warning-bg text-warning',
};

export function findModuleForUrl(url: string): ModuleDef | null {
  return (
    [...MODULES, ORGANIZATION_SECTION].find((m) => m.navItems.some((item) => url.startsWith(item.routerLink))) ?? null
  );
}
