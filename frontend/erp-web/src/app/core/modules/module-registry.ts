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
  /** Hide this nav item when the logged-in user does not hold this permission.
   *  Shell's visibleNavItems() checks both requiresModule and requiresPermission. */
  requiresPermission?: string;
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
  /** Minimum permission a user must hold to see this module in the switcher.
   *  Undefined = visible to all authenticated users of an entitled org. */
  requiresPermission?: string;
  navItems: ModuleNavItem[];
  /** Override the module id used for AI report provider lookup.
   *  Needed when two modules share the same entitlement code (e.g. CRM and Marketing
   *  both use code 'CRM') but should show different AI report providers. */
  aiModuleId?: string;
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
    requiresPermission: 'ESS.View',
    navItems: [
      // ── Admin / HR ───────────────────────────────────────────────────────
      { routerLink: '/hr/dashboard',  icon: 'home',         label: 'Dashboard',        group: 'People',        requiresPermission: 'Employee.View' },
      { routerLink: '/hr/analytics',  icon: 'trending-up',  label: 'People Analytics',                          requiresPermission: 'Employee.Update' },
      { routerLink: '/hr/directory',  icon: 'grid',         label: 'Directory',                                 requiresPermission: 'Employee.View' },
      { routerLink: '/hr/employees',  icon: 'users',        label: 'Employees',                                 requiresPermission: 'Employee.Update' },
      { routerLink: '/hr/org-chart',  icon: 'sitemap',      label: 'Org Chart',                                 requiresPermission: 'Employee.View' },
      {
        routerLink: '/hr/onboarding', icon: 'check-circle', label: 'Onboarding', group: 'Lifecycle',
        requiresPermission: 'Employee.Onboard',
        children: [{ routerLink: '/hr/onboarding/dashboard', icon: 'home', label: 'Dashboard' }],
      },
      { routerLink: '/hr/offboarding', icon: 'x-circle', label: 'Offboarding', requiresPermission: 'Employee.Offboard' },
      { routerLink: '/hr/probation', icon: 'clock', label: 'Probation Tracking', requiresPermission: 'Employee.Update' },
      { routerLink: '/hr/notice-period', icon: 'logout', label: 'Notice Period', requiresPermission: 'Employee.Update' },
      {
        routerLink: '/hr/attendance', icon: 'clock', label: 'Attendance', group: 'Work & Time',
        requiresPermission: 'Attendance.View',
        children: [
          { routerLink: '/hr/attendance/face-enroll', icon: 'camera',          label: 'Face Enrolment' },
          { routerLink: '/hr/attendance/face-kiosk',  icon: 'identification',  label: 'Face Kiosk' },
        ],
      },
      { routerLink: '/hr/timesheet',      icon: 'file-text',    label: 'Timesheet',         requiresPermission: 'Attendance.View' },
      { routerLink: '/hr/activity',       icon: 'activity',     label: 'Activity Monitor',  requiresPermission: 'Attendance.View' },
      { routerLink: '/hr/shift-rota',     icon: 'calendar-days', label: 'Shift Rota',       requiresPermission: 'User.Manage' },
      { routerLink: '/hr/shift-swap',     icon: 'refresh',      label: 'Shift Swap',        requiresPermission: 'Employee.Update' },
      { routerLink: '/hr/geo-fence-zones', icon: 'map-pin',     label: 'Geo-fence Zones',   requiresPermission: 'User.Manage' },
      {
        routerLink: '/hr/leave', icon: 'calendar', label: 'Leave', group: 'Leave',
        requiresPermission: 'Leave.View',
        children: [
          { routerLink: '/hr/leave/dashboard',  icon: 'home',       label: 'Dashboard' },
          { routerLink: '/hr/leave/types',      icon: 'file-text',  label: 'Leave Types' },
          { routerLink: '/hr/leave/balances',   icon: 'bar-chart',  label: 'Balances' },
          { routerLink: '/hr/leave/calendar',   icon: 'calendar',   label: 'Calendar' },
          { routerLink: '/hr/leave/apply',      icon: 'plus',       label: 'Apply for Leave' },
        ],
      },
      { routerLink: '/hr/leave/encashment-requests', icon: 'banknote',  label: 'Encashment Requests', requiresPermission: 'Leave.Approve' },
      { routerLink: '/hr/holidays',                  icon: 'calendar',  label: 'Holidays',             requiresPermission: 'Holiday.View' },
      { routerLink: '/hr/calendar',                  icon: 'calendar',  label: 'HR Calendar',          requiresPermission: 'Leave.View' },
      { routerLink: '/hr/approvals',                 icon: 'check-circle', label: 'Approvals',          requiresPermission: 'Leave.Approve' },
      { routerLink: '/hr/skills',          icon: 'star',    label: 'Skills',         group: 'Development', requiresPermission: 'Employee.Update' },
      { routerLink: '/hr/certifications', icon: 'award',   label: 'Certifications',                       requiresPermission: 'Employee.View' },
      {
        routerLink: '/hr/training', icon: 'book-open', label: 'Training',
        requiresPermission: 'Employee.Update',
        children: [{ routerLink: '/hr/training/dashboard', icon: 'home', label: 'Dashboard' }],
      },
      { routerLink: '/hr/surveys', icon: 'trending-up', label: 'Surveys', requiresPermission: 'Survey.View' },
      {
        routerLink: '/hr/review-cycles', icon: 'clipboard-list', label: 'Review Cycles',
        requiresPermission: 'Review.ManageCycle',
        children: [
          { routerLink: '/hr/review-cycles/dashboard',  icon: 'home',      label: 'Dashboard' },
          { routerLink: '/hr/review-cycles/templates',  icon: 'file-text', label: 'Review Templates' },
        ],
      },
      { routerLink: '/hr/calibration', icon: 'trending-up', label: 'Performance Calibration', requiresPermission: 'Review.ManageCycle' },
      {
        routerLink: '/hr/recruitment', icon: 'clipboard-list', label: 'Recruitment',
        requiresPermission: 'Recruitment.View',
        children: [{ routerLink: '/hr/recruitment/dashboard', icon: 'home', label: 'Dashboard' }],
      },
      { routerLink: '/hr/assets',             icon: 'briefcase',    label: 'IT Assets',           group: 'Admin & Config', requiresPermission: 'Asset.View' },
      { routerLink: '/hr/employee-documents', icon: 'paperclip',    label: 'Employee Documents',                          requiresPermission: 'Employee.Update' },
      { routerLink: '/hr/employee-cases',     icon: 'alert-circle', label: 'Employee Cases',                              requiresPermission: 'EmployeeCase.View' },
      { routerLink: '/hr/reports',            icon: 'bar-chart',    label: 'HR Reports',                                  requiresPermission: 'Employee.View' },

      // ── Manager ──────────────────────────────────────────────────────────
      { routerLink: '/hr/my-team',              icon: 'users',        label: 'My Team',           group: 'My Team', requiresPermission: 'Team.View' },
      { routerLink: '/hr/team-attendance',      icon: 'clock',        label: 'Team Attendance',                     requiresPermission: 'Team.View' },
      { routerLink: '/hr/team-leave-calendar',  icon: 'calendar',     label: 'Team Leave Calendar',                 requiresPermission: 'Team.View' },
      { routerLink: '/hr/team-performance',     icon: 'trending-up',  label: 'Team Performance',                    requiresPermission: 'Review.ManageTeam' },

      // ── Self Service ─────────────────────────────────────────────────────
      { routerLink: '/my-workspace',       icon: 'briefcase',    label: 'My Workspace',          group: 'Self Service', requiresPermission: 'ESS.View' },
      { routerLink: '/hr/activity/my',     icon: 'activity',     label: 'My Activity',           requiresPermission: 'ESS.CheckIn' },
      { routerLink: '/my-attendance',      icon: 'clock',        label: 'My Attendance',         requiresPermission: 'ESS.CheckIn' },
      { routerLink: '/my-leave',           icon: 'calendar',     label: 'My Leave',              requiresPermission: 'ESS.RequestLeave' },
      { routerLink: '/my-tasks',           icon: 'clipboard-list', label: 'My Tasks',            requiresModule: 'PROJECTS', requiresPermission: 'ESS.View' },
      { routerLink: '/my-performance',     icon: 'trending-up',  label: 'My Performance',        requiresPermission: 'ESS.View' },
      { routerLink: '/my-training',        icon: 'book-open',    label: 'My Training',           requiresPermission: 'ESS.View' },
      { routerLink: '/my-payslips',        icon: 'banknote',     label: 'My Payslips',           requiresPermission: 'ESS.View' },
      { routerLink: '/my-reimbursements',  icon: 'banknote',     label: 'My Reimbursements',     requiresPermission: 'ESS.SubmitClaim' },
      { routerLink: '/my-expense-claims', icon: 'banknote',     label: 'My Expense Claims',      requiresPermission: 'ESS.SubmitClaim' },
      { routerLink: '/my-announcements',  icon: 'inbox',        label: 'Announcements',          requiresPermission: 'ESS.View' },
      { routerLink: '/my-onboarding',     icon: 'clipboard-list', label: 'My Onboarding',        requiresPermission: 'ESS.View' },
      { routerLink: '/my-team',           icon: 'users',        label: 'My Team',                requiresPermission: 'ESS.View' },
      { routerLink: '/my-goals',          icon: 'target',       label: 'My Goals',               requiresPermission: 'ESS.View' },
      { routerLink: '/my-loans',           icon: 'banknote',     label: 'My Loans',              requiresPermission: 'ESS.RequestLoan' },
      { routerLink: '/my-insurance',       icon: 'shield-check', label: 'My Insurance',          requiresPermission: 'ESS.EnrolInsurance' },
      { routerLink: '/my-tax-declaration', icon: 'shield-check', label: 'My Tax Declaration',    requiresPermission: 'ESS.SubmitTaxDeclaration' },
      { routerLink: '/my-documents',       icon: 'file-text',    label: 'My Documents',          requiresPermission: 'ESS.View' },
      { routerLink: '/my-dependents',      icon: 'users',        label: 'My Dependents',         requiresPermission: 'ESS.View' },
      { routerLink: '/my-nominations',     icon: 'award',        label: 'PF / Gratuity Nominations', requiresPermission: 'ESS.View' },
      { routerLink: '/my-cases',           icon: 'alert-circle', label: 'Raise a Concern',       requiresPermission: 'ESS.RaiseCase' },
    ],
  },
  {
    code: 'PAYROLL',
    title: 'Payroll',
    icon: 'wallet',
    tone: 'success',
    homeRoute: '/payroll/dashboard',
    requiresPermission: 'Payroll.View',
    navItems: [
      { routerLink: '/payroll/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview', requiresPermission: 'Payroll.View' },
      { routerLink: '/payroll/payslips', icon: 'file-text', label: 'Payslip Explorer', requiresPermission: 'Payroll.View' },
      { routerLink: '/payroll/compensation', icon: 'banknote', label: 'Compensation', group: 'Compensation', requiresPermission: 'SalaryStructure.View' },
      { routerLink: '/payroll/salary-structures', icon: 'banknote', label: 'Salary Structures', requiresPermission: 'SalaryStructure.View' },
      { routerLink: '/payroll/salary-revisions', icon: 'trending-up', label: 'Salary Revisions', requiresPermission: 'SalaryStructure.Set' },
      { routerLink: '/payroll/tax-slabs', icon: 'clipboard-list', label: 'Tax Slabs', group: 'Compliance', requiresPermission: 'Tax.View' },
      { routerLink: '/payroll/professional-tax-slabs', icon: 'file-text', label: 'Professional Tax Slabs', requiresPermission: 'Tax.View' },
      { routerLink: '/payroll/tax-declarations', icon: 'shield-check', label: 'Tax Declarations', requiresPermission: 'TaxDeclaration.View' },
      { routerLink: '/payroll/tax-declaration-windows', icon: 'calendar', label: 'Declaration Windows', requiresPermission: 'TaxDeclaration.Manage' },
      { routerLink: '/payroll/proof-upload-windows', icon: 'upload', label: 'Proof Upload Windows', requiresPermission: 'TaxDeclaration.Manage' },
      { routerLink: '/payroll/prior-employer-incomes', icon: 'archive', label: 'Prior Employer Incomes', requiresPermission: 'PriorEmployerIncome.View' },
      { routerLink: '/payroll/compliance-exports', icon: 'download', label: 'Compliance Exports', requiresPermission: 'Tax.View' },
      { routerLink: '/payroll/runs', icon: 'wallet', label: 'Payroll Runs', group: 'Payroll', requiresPermission: 'Payroll.Run' },
      { routerLink: '/payroll/final-settlement', icon: 'logout', label: 'Final Settlement', requiresPermission: 'Payroll.Run' },
      { routerLink: '/payroll/loans', icon: 'briefcase', label: 'Loans', requiresPermission: 'Loan.View' },
      { routerLink: '/payroll/lop', icon: 'clock', label: 'LOP Management', requiresPermission: 'Payroll.View' },
      { routerLink: '/payroll/reimbursements', icon: 'inbox', label: 'Reimbursements', requiresPermission: 'Reimbursement.View' },
      { routerLink: '/payroll/bonuses', icon: 'star', label: 'Bonuses', requiresPermission: 'Bonus.View' },
      { routerLink: '/payroll/gratuity', icon: 'award', label: 'Gratuity Liability', requiresPermission: 'Payroll.View' },
      { routerLink: '/payroll/reports', icon: 'trending-up', label: 'Reports', group: 'Reports', requiresPermission: 'Payroll.View' },
    ],
  },
  {
    code: 'BENEFITS',
    title: 'Benefits',
    icon: 'shield',
    tone: 'accent',
    homeRoute: '/payroll/benefits/dashboard',
    requiresPermission: 'Pf.View',
    navItems: [
      { routerLink: '/payroll/benefits/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview', requiresPermission: 'Pf.View' },
      { routerLink: '/payroll/benefits', icon: 'shield', label: 'Benefits (PF)', group: 'Plans', requiresPermission: 'Pf.View' },
      { routerLink: '/payroll/esi', icon: 'shield', label: 'Benefits (ESI)', requiresPermission: 'Esi.View' },
      { routerLink: '/payroll/insurance-plans', icon: 'shield-check', label: 'Insurance Plans', requiresPermission: 'Insurance.View' },
      { routerLink: '/payroll/insurance-plans/enrollments', icon: 'users', label: 'Insurance Enrollments', requiresPermission: 'Insurance.View' },
    ],
  },
  {
    code: 'CRM',
    title: 'CRM',
    icon: 'trending-up',
    tone: 'warning',
    homeRoute: '/crm/dashboard',
    requiresPermission: 'Lead.View',
    navItems: [
      { routerLink: '/crm/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview', requiresPermission: 'Lead.View' },
      { routerLink: '/crm/inbox', icon: 'inbox', label: 'Inbox', requiresPermission: 'Lead.View' },
      { routerLink: '/crm/inbox/whatsapp-templates', icon: 'file-text', label: 'WA Templates', requiresPermission: 'Lead.View' },
      { routerLink: '/crm/broadcast', icon: 'megaphone', label: 'Broadcast', requiresPermission: 'Lead.Manage' },
      { routerLink: '/crm/reports', icon: 'file-text', label: 'Reports', requiresPermission: 'Lead.View' },
      { routerLink: '/crm/pipeline', icon: 'target', label: 'Pipeline', group: 'Pipeline', requiresPermission: 'Opportunity.View' },
      { routerLink: '/crm/leads', icon: 'user-circle', label: 'Leads', requiresPermission: 'Lead.View' },
      { routerLink: '/crm/contacts', icon: 'users', label: 'Contacts', requiresPermission: 'Contact.View' },
      { routerLink: '/crm/opportunities', icon: 'banknote', label: 'Opportunities', requiresPermission: 'Opportunity.View' },
      { routerLink: '/crm/activities', icon: 'clipboard-list', label: 'Activities', group: 'Activity', requiresPermission: 'Lead.View' },
      { routerLink: '/crm/goals', icon: 'flag', label: 'Sales Goals', requiresPermission: 'Lead.View' },
      { routerLink: '/crm/sequences', icon: 'mail-open', label: 'Sequences', requiresPermission: 'Lead.View' },
      { routerLink: '/crm/automation/whatsapp', icon: 'chat-bubble-left-right', label: 'WA Automation', group: 'Automation', requiresPermission: 'Automation.View' },
      { routerLink: '/crm/automation/instagram', icon: 'camera', label: 'IG Automation', requiresPermission: 'Automation.View' },
      { routerLink: '/crm/automation/ai-calls', icon: 'microphone', label: 'AI Call Agents', requiresPermission: 'AiCallAgent.View' },
    ],
  },
  {
    code: 'PROJECTS',
    title: 'Projects',
    icon: 'briefcase',
    tone: 'accent',
    homeRoute: '/projects/dashboard',
    requiresPermission: 'Project.View',
    navItems: [
      { routerLink: '/projects/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview', requiresPermission: 'Project.View' },
      { routerLink: '/projects', icon: 'briefcase', label: 'All Projects', group: 'Work', requiresPermission: 'Project.View' },
      { routerLink: '/projects/time-tracking', icon: 'clock', label: 'Time Tracking', requiresPermission: 'Project.View' },
      { routerLink: '/projects/billing-report', icon: 'bar-chart', label: 'Billing Report', requiresPermission: 'Project.View' },
      { routerLink: '/projects/resources', icon: 'users', label: 'Resource Utilisation', requiresPermission: 'Project.View' },
    ],
  },
  {
    code: 'INVENTORY',
    title: 'Inventory',
    icon: 'package',
    tone: 'success',
    homeRoute: '/inventory/dashboard',
    requiresPermission: 'Inventory.View',
    navItems: [
      { routerLink: '/inventory/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/inventory/products', icon: 'package', label: 'Products' },
      { routerLink: '/inventory/items', icon: 'list', label: 'Stock Items' },
      { routerLink: '/inventory/movements', icon: 'activity', label: 'Movements' },
      { routerLink: '/inventory/categories', icon: 'grid', label: 'Categories' },
      { routerLink: '/inventory/reorder', icon: 'alert-circle', label: 'Reorder Suggestions', group: 'Operations' },
      { routerLink: '/inventory/batch-adjust', icon: 'refresh', label: 'Batch Adjust' },
      { routerLink: '/inventory/adj-approvals', icon: 'shield-check', label: 'Adj. Approvals' },
      { routerLink: '/inventory/import', icon: 'arrow-up', label: 'Import Products' },
      { routerLink: '/inventory/transfers', icon: 'arrow-right', label: 'Stock Transfers' },
      { routerLink: '/inventory/cycle-count', icon: 'clipboard-check', label: 'Cycle Count' },
      { routerLink: '/inventory/supplier-prices', icon: 'tag', label: 'Supplier Prices' },
      { routerLink: '/inventory/warehouses', icon: 'home', label: 'Warehouses', group: 'Masters' },
      { routerLink: '/inventory/valuation', icon: 'trending-up', label: 'Stock Valuation', group: 'Reports' },
      { routerLink: '/inventory/lots', icon: 'box', label: 'Lot & Serial Tracking' },
      { routerLink: '/inventory/variants', icon: 'grid', label: 'Product Variants' },
      { routerLink: '/inventory/reports', icon: 'bar-chart', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'PURCHASING',
    title: 'Purchasing',
    icon: 'shopping-cart',
    tone: 'accent',
    homeRoute: '/purchasing/dashboard',
    requiresPermission: 'Purchasing.View',
    navItems: [
      { routerLink: '/purchasing/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/purchasing/suppliers', icon: 'building', label: 'Suppliers' },
      { routerLink: '/purchasing/orders', icon: 'shopping-cart', label: 'Purchase Orders', group: 'Procurement' },
      { routerLink: '/purchasing/invoices', icon: 'file-text', label: 'Supplier Invoices' },
      { routerLink: '/purchasing/rfqs', icon: 'clipboard-list', label: 'RFQs' },
      { routerLink: '/purchasing/grn', icon: 'truck', label: 'GRN' },
      { routerLink: '/purchasing/debit-notes', icon: 'file-minus', label: 'Debit Notes' },
      { routerLink: '/purchasing/requisitions', icon: 'clipboard-check', label: 'Requisitions' },
      { routerLink: '/purchasing/reorder-alerts', icon: 'alert-triangle', label: 'Reorder Alerts', group: 'Operations' },
      { routerLink: '/purchasing/payment-schedules', icon: 'calendar', label: 'Payment Schedules', group: 'Finance' },
      { routerLink: '/purchasing/budgets', icon: 'target', label: 'Budget vs Actual' },
      { routerLink: '/purchasing/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'SALES',
    title: 'Sales',
    icon: 'trending-up',
    tone: 'success',
    homeRoute: '/sales/dashboard',
    requiresPermission: 'Sales.View',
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
      { routerLink: '/sales/price-lists', icon: 'tag', label: 'Price Lists', group: 'Pricing' },
      { routerLink: '/sales/ar-aging', icon: 'bar-chart', label: 'AR Aging', group: 'Reports' },
      { routerLink: '/sales/reports', icon: 'trending-up', label: 'Reports' },
      { routerLink: '/sales/returns', icon: 'arrow-left', label: 'Sales Returns', group: 'Operations' },
      { routerLink: '/sales/dunning', icon: 'bell', label: 'Dunning' },
    ],
  },
  {
    code: 'QUALITY',
    title: 'Quality',
    icon: 'check-circle',
    tone: 'primary',
    homeRoute: '/quality/dashboard',
    requiresPermission: 'Quality.View',
    navItems: [
      { routerLink: '/quality/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/quality/inspections', icon: 'check-circle', label: 'Inspections', group: 'Operations' },
      { routerLink: '/quality/ncrs', icon: 'alert-triangle', label: 'Non-Conformances' },
      { routerLink: '/quality/corrective-actions', icon: 'alert-circle', label: 'Corrective Actions' },
      { routerLink: '/quality/templates', icon: 'template', label: 'Inspection Templates', group: 'Setup' },
      { routerLink: '/quality/aql-plans', icon: 'list', label: 'AQL Sampling Plans' },
      { routerLink: '/quality/documents', icon: 'file-text', label: 'Document Control' },
      { routerLink: '/quality/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'FINANCE',
    title: 'Finance',
    icon: 'wallet',
    tone: 'success',
    homeRoute: '/finance/dashboard',
    requiresPermission: 'Finance.View',
    navItems: [
      { routerLink: '/finance/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/finance/accounts', icon: 'wallet', label: 'Chart of Accounts', group: 'Accounting' },
      { routerLink: '/finance/journal', icon: 'file-text', label: 'Journal Entries' },
      { routerLink: '/finance/budget', icon: 'target', label: 'Budget vs Actual' },
      { routerLink: '/finance/bank-reconciliation', icon: 'banknote', label: 'Bank Reconciliation' },
      { routerLink: '/finance/gst-returns', icon: 'percent', label: 'GST Returns', group: 'Tax' },
      { routerLink: '/finance/expense-claims', icon: 'file-text', label: 'Expense Claims' },
      { routerLink: '/finance/recurring-journals', icon: 'refresh', label: 'Recurring Journals' },
      { routerLink: '/finance/periods', icon: 'calendar', label: 'Financial Periods', group: 'Controls' },
      { routerLink: '/finance/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'PRODUCTION',
    title: 'Manufacturing',
    icon: 'settings',
    tone: 'accent',
    homeRoute: '/production/dashboard',
    requiresPermission: 'Production.View',
    navItems: [
      { routerLink: '/production/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/production/bom', icon: 'clipboard-list', label: 'Bills of Materials', group: 'Manufacturing' },
      { routerLink: '/production/work-orders', icon: 'settings', label: 'Work Orders' },
      { routerLink: '/production/work-centers', icon: 'settings', label: 'Work Centers' },
      { routerLink: '/production/gantt', icon: 'calendar', label: 'Gantt Schedule' },
      { routerLink: '/production/mrp', icon: 'package', label: 'MRP', group: 'Planning' },
      { routerLink: '/production/capacity', icon: 'bar-chart', label: 'Capacity Planning' },
      { routerLink: '/production/reports', icon: 'trending-up', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'POS',
    title: 'Point of Sale',
    icon: 'shopping-cart',
    tone: 'success',
    homeRoute: '/pos/dashboard',
    requiresPermission: 'Pos.View',
    navItems: [
      { routerLink: '/pos/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/pos/sell', icon: 'shopping-cart', label: 'New Sale', group: 'Terminal' },
      { routerLink: '/pos/history', icon: 'clock', label: 'Sales History' },
      { routerLink: '/pos/reports', icon: 'bar-chart', label: 'Reports', group: 'Analytics' },
      { routerLink: '/pos/gst-report', icon: 'file-text', label: 'GST Summary' },
      { routerLink: '/pos/shift-close', icon: 'calendar', label: 'Shift Close' },
      { routerLink: '/pos/profit-loss', icon: 'trending-up', label: 'Profit & Loss' },
      { routerLink: '/pos/discount-rules', icon: 'percent', label: 'Discount Rules', group: 'Configuration', requiresPermission: 'Pos.Manage' },
      { routerLink: '/pos/settings', icon: 'settings', label: 'POS Settings', requiresPermission: 'Pos.Manage' },
    ],
  },
  {
    code: 'ASSETS',
    title: 'Asset Management',
    icon: 'briefcase',
    tone: 'warning',
    homeRoute: '/assets/dashboard',
    requiresPermission: 'FixedAsset.View',
    navItems: [
      { routerLink: '/assets/dashboard', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/assets', icon: 'briefcase', label: 'Assets' },
      { routerLink: '/assets/depreciation', icon: 'trending-up', label: 'Depreciation' },
      { routerLink: '/assets/audits', icon: 'clipboard-check', label: 'Audits', group: 'Workflows' },
      { routerLink: '/assets/transfers', icon: 'refresh', label: 'Transfers' },
      { routerLink: '/assets/transfers/settings', icon: 'settings', label: 'Transfer Approval', group: 'Workflows', requiresPermission: 'FixedAsset.ApproveTransfer' },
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
    requiresPermission: 'Contract.View',
    navItems: [
      { routerLink: '/contracts', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/contracts/list', icon: 'file-text', label: 'All Contracts', group: 'Contracts' },
      { routerLink: '/contracts/bulk', icon: 'copy', label: 'Bulk Generate', group: 'Contracts' },
      { routerLink: '/contracts/templates', icon: 'clipboard-list', label: 'Templates', group: 'Contracts' },
      { routerLink: '/contracts/clauses', icon: 'book-open', label: 'Clause Library', group: 'Contracts' },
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
    requiresPermission: 'Maintenance.View',
    navItems: [
      { routerLink: '/maintenance', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/maintenance/schedules', icon: 'calendar', label: 'Schedules', group: 'Maintenance' },
      { routerLink: '/maintenance/work-orders', icon: 'clipboard-list', label: 'Work Orders' },
      { routerLink: '/maintenance/calendar', icon: 'calendar', label: 'Calendar' },
      { routerLink: '/maintenance/reports', icon: 'bar-chart', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'SUBSCRIPTIONS',
    title: 'Subscriptions',
    icon: 'refresh',
    tone: 'success',
    homeRoute: '/subscriptions',
    requiresPermission: 'Subscription.View',
    navItems: [
      { routerLink: '/subscriptions', icon: 'home', label: 'Dashboard', group: 'Overview' },
      { routerLink: '/subscriptions/plans', icon: 'tag', label: 'Plans', group: 'Setup' },
      { routerLink: '/subscriptions/list', icon: 'users', label: 'Subscribers', group: 'Billing' },
      { routerLink: '/subscriptions/reports', icon: 'bar-chart', label: 'Reports', group: 'Reports' },
    ],
  },
  {
    code: 'CRM',
    title: 'Marketing',
    icon: 'megaphone',
    tone: 'accent',
    homeRoute: '/marketing/dashboard',
    requiresPermission: 'Lead.Manage',
    aiModuleId: 'Marketing',
    navItems: [
      { routerLink: '/marketing/dashboard',              icon: 'home',                  label: 'Dashboard',        group: 'Overview',    requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/campaigns',              icon: 'megaphone',             label: 'Campaigns',                              requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/inbox',                  icon: 'inbox',                 label: 'Inbox',                                  requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/segments',               icon: 'users',                 label: 'Segments',                               requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/analytics',              icon: 'chart-bar',             label: 'Analytics',                              requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/templates',              icon: 'file-text',             label: 'Templates',                              requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/automations/whatsapp',   icon: 'chat-bubble-left-right',label: 'WA Automation',    group: 'Automation',  requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/automations/facebook',   icon: 'users',                 label: 'FB Automation',                          requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/automations/instagram',  icon: 'photo',                 label: 'IG Automation',                          requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/automations/ai-call',    icon: 'phone',                 label: 'AI Call Agents',                         requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/social-pages',            icon: 'megaphone',             label: 'Social Pages',     group: 'Publish',       requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/scheduler',              icon: 'calendar',              label: 'Scheduler',        group: 'Campaigns',     requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/ab-testing',             icon: 'chart-bar',             label: 'A/B Testing',                              requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/link-tracker',           icon: 'link',                  label: 'Link Tracker',                             requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/roi',                    icon: 'trending-up',           label: 'Campaign ROI',                             requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/contact-import',         icon: 'upload',                label: 'Contact Import',   group: 'Audience',      requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/consent',                icon: 'shield-check',          label: 'Opt-in / Opt-out',                         requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/audience-insights',      icon: 'users',                 label: 'Audience Insights',                        requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/catalog',                icon: 'package',               label: 'WA Catalog',       group: 'Content',       requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/forms',                  icon: 'clipboard-list',        label: 'Web Forms',                                requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/qr-codes',               icon: 'qr-code',               label: 'QR Codes',                                 requiresPermission: 'Lead.Manage' },
      { routerLink: '/marketing/settings/channels',      icon: 'settings',              label: 'Channels',         group: 'Settings',      requiresPermission: 'Lead.Manage' },
    ],
  },
  {
    code: 'WORKFLOWS',
    title: 'Workflows',
    icon: 'sitemap',
    tone: 'primary',
    homeRoute: '/workflows/dashboard',
    requiresPermission: 'Workflow.View',
    navItems: [
      { routerLink: '/workflows/dashboard', icon: 'home',         label: 'Dashboard',         group: 'Overview' },
      { routerLink: '/workflows',           icon: 'sitemap',      label: 'Definitions',       group: 'Overview' },
      { routerLink: '/workflows/pending',   icon: 'clock',        label: 'Pending Approvals', group: 'Overview' },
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
  homeRoute: '/organisation/users',
  navItems: [
    { routerLink: '/organisation/framework', icon: 'settings', label: 'Framework', group: 'Admin', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/users', icon: 'users', label: 'Users', requiresPermission: 'User.Manage' },
    { routerLink: '/team/roles', icon: 'shield-check', label: 'Role Permissions', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/activity-log', icon: 'clock', label: 'Activity Log', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/audit-log', icon: 'activity', label: 'Audit Log', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/profile', icon: 'building', label: 'Organisation Profile', group: 'Company', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/sso', icon: 'key', label: 'SSO / Identity', requiresPermission: 'User.Manage' },
    {
      routerLink: '/organisation/billing', icon: 'wallet', label: 'Plan & Billing', requiresPermission: 'Billing.View',
      children: [
        { routerLink: '/organisation/billing', icon: 'home', label: 'Overview' },
        { routerLink: '/organisation/billing/plans', icon: 'sparkle', label: 'Plans' },
        { routerLink: '/organisation/billing/addons', icon: 'grid', label: 'Add-ons' },
        { routerLink: '/organisation/billing/invoices', icon: 'file-text', label: 'Invoices' },
      ],
    },
    { routerLink: '/organisation/announcements', icon: 'bell', label: 'Announcements', requiresPermission: 'Organisation.ManageAnnouncements' },
    { routerLink: '/organisation/documents', icon: 'paperclip', label: 'Company Documents', requiresPermission: 'Organisation.ManageDocuments' },
    { routerLink: '/organisation/communication', icon: 'mail', label: 'Email Settings', group: 'Communication', requiresPermission: 'User.Manage' },
    {
      routerLink: '/organisation/email', icon: 'inbox', label: 'Email', requiresPermission: 'Organisation.ManageEmail',
      children: [
        { routerLink: '/organisation/email/communications', icon: 'inbox', label: 'Communications' },
        { routerLink: '/organisation/email/queue', icon: 'refresh', label: 'Email Queue' },
        { routerLink: '/organisation/email/accounts', icon: 'users', label: 'Email Accounts' },
        { routerLink: '/organisation/email/templates', icon: 'file-text', label: 'Email Templates' },
      ],
    },
    { routerLink: '/scheduled-reports', icon: 'calendar', label: 'Scheduled Reports', group: 'Automation', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/custom-fields', icon: 'settings', label: 'Custom Fields', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/compliance-profile', icon: 'shield-check', label: 'Compliance Profile', group: 'Settings', requiresPermission: 'Organisation.ManageComplianceProfile' },
    { routerLink: '/organisation/ai-settings', icon: 'sparkle', label: 'AI Features', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/activity-settings', icon: 'laptop', label: 'Activity Monitoring', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/work-schedule', icon: 'calendar-days', label: 'Work Schedule', requiresPermission: 'User.Manage' },
    { routerLink: '/organisation/biometric-devices', icon: 'shield-check', label: 'Biometric Devices', requiresModule: 'HR', requiresPermission: 'BiometricDevice.View' },
    { routerLink: '/hr/departments', icon: 'building', label: 'Departments', requiresModule: 'HR', group: 'HR Config', requiresPermission: 'Employee.View' },
    { routerLink: '/hr/designations', icon: 'briefcase', label: 'Designations', requiresModule: 'HR', requiresPermission: 'Employee.View' },
    { routerLink: '/hr/branches', icon: 'building', label: 'Branches', requiresModule: 'HR', requiresPermission: 'Employee.View' },
    { routerLink: '/hr/shifts', icon: 'clock', label: 'Shifts', requiresModule: 'HR', requiresPermission: 'Employee.View' },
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
