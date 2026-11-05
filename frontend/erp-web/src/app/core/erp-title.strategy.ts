import { Injectable, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';

const APP_NAME = 'StackKit Labs ERP Platform';

const UUID_RE = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

const SEGMENT_OVERRIDES: Record<string, string> = {
  'login': 'Sign In',
  'signup': 'Sign Up',
  'forgot-password': 'Forgot Password',
  'reset-password': 'Reset Password',
  'desktop': 'Dashboard',
  'my-workspace': 'My Workspace',
  'my-leave': 'My Leave',
  'my-attendance': 'My Attendance',
  'my-payslips': 'My Payslips',
  'my-loans': 'My Loans',
  'my-reimbursements': 'My Reimbursements',
  'my-performance': 'My Performance',
  'my-tax-declaration': 'My Tax Declaration',
  'my-documents': 'My Documents',
  'my-cases': 'My Cases',
  'my-training': 'My Training',
  'my-tasks': 'My Tasks',
  'my-nominations': 'My Nominations',
  'my-dependents': 'My Dependents',
  'org-chart': 'Org Chart',
  'shift-rota': 'Shift Rota',
  'geo-fence-zones': 'Geo-Fence Zones',
  'review-cycles': 'Review Cycles',
  'bom': 'Bill of Materials',
  'grn': 'GRN',
  'rfqs': 'RFQs',
  'lop': 'LOP Management',
  'gst-returns': 'GST Returns',
  'bank-reconciliation': 'Bank Reconciliation',
  'pos': 'Point of Sale',
  'portal': 'My Applications',
  'verify': 'Verify',
};

@Injectable({ providedIn: 'root' })
export class ErpTitleStrategy extends TitleStrategy {
  private readonly title = inject(Title);

  override updateTitle(snapshot: RouterStateSnapshot): void {
    const routeTitle = this.buildTitle(snapshot);
    if (routeTitle) {
      this.title.setTitle(`${routeTitle} | ${APP_NAME}`);
      return;
    }

    const page = this.pageFromUrl(snapshot.url);
    this.title.setTitle(page ? `${page} | ${APP_NAME}` : APP_NAME);
  }

  private pageFromUrl(url: string): string {
    const path = url.split('?')[0].split('#')[0];
    const segments = path.split('/').filter(s => s && !UUID_RE.test(s));
    if (segments.length === 0) return '';

    const last = segments.at(-1)!;

    if (SEGMENT_OVERRIDES[last]) return SEGMENT_OVERRIDES[last];

    return last.split('-').map(w => w.charAt(0).toUpperCase() + w.slice(1)).join(' ');
  }
}
