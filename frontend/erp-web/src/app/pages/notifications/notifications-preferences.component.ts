import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NotificationPreference, NotificationService } from '../../core/notifications/notification.service';
import { ToastService } from '../../core/toast/toast.service';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';

const CATEGORY_LABELS: Record<string, { label: string; group: string }> = {
  LeaveDecision:                  { label: 'Leave decisions',                   group: 'HR' },
  Recruitment:                    { label: 'Recruitment updates',                group: 'HR' },
  ReviewReady:                    { label: 'Performance reviews',                group: 'HR' },
  GrievanceDecision:              { label: 'Grievance decisions',                group: 'HR' },
  ShiftRotaAssigned:              { label: 'Shift rota assigned',                group: 'HR' },
  NoticePeriodStarted:            { label: 'Notice period started',              group: 'HR' },
  SalaryRevisionDecision:         { label: 'Salary revision decisions',          group: 'Payroll' },
  TaxDeclarationWindowOpened:     { label: 'Tax declaration window',             group: 'Payroll' },
  ProofDocumentReviewDecision:    { label: 'Proof document review',              group: 'Payroll' },
  SurveyPublished:                { label: 'Surveys',                            group: 'General' },
  Announcement:                   { label: 'Announcements',                      group: 'General' },
  DeviceAlert:                    { label: 'Device alerts',                      group: 'General' },
  LowStock:                       { label: 'Low stock alerts',                   group: 'Inventory' },
  StockTransferCompleted:         { label: 'Stock transfers',                    group: 'Inventory' },
  StockAdjustmentApprovalRequested: { label: 'Stock adjustment approvals',       group: 'Inventory' },
  NewSalesOrder:                  { label: 'New sales orders',                   group: 'Sales & CRM' },
  QuotationAccepted:              { label: 'Quotation accepted',                 group: 'Sales & CRM' },
  TicketAssigned:                 { label: 'Support ticket assigned',            group: 'Sales & CRM' },
  PurchaseOrderApproved:          { label: 'Purchase order approved',            group: 'Purchasing' },
  RfqReceived:                    { label: 'RFQ received',                       group: 'Purchasing' },
  InspectionFailed:               { label: 'Failed inspections',                 group: 'Quality' },
  CorrectiveActionOverdue:        { label: 'Overdue corrective actions',         group: 'Quality' },
  WorkOrderCompleted:             { label: 'Work order completed',               group: 'Production' },
  AssetDueForDepreciation:        { label: 'Asset depreciation due',             group: 'Assets' },
  AssetTransferApprovalRequested: { label: 'Asset transfer approvals',           group: 'Assets' },
  ContractApprovalRequested:      { label: 'Contract approvals',                 group: 'Contracts' },
  WorkflowApprovalRequested:      { label: 'Workflow approvals',                 group: 'Workflows' },
  WorkflowDecision:               { label: 'Workflow decisions',                 group: 'Workflows' },
  SubscriptionTicketRaised:       { label: 'Subscription support tickets',       group: 'Subscriptions' },
  ScheduledReportDelivered:       { label: 'Scheduled report delivery',          group: 'Reports' },
};

interface GroupedPreference {
  group: string;
  items: { category: string; label: string; enabled: boolean }[];
}

@Component({
  selector: 'app-notifications-preferences',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, CardComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './notifications-preferences.component.html',
})
export class NotificationsPreferencesComponent implements OnInit {
  private readonly notificationService = inject(NotificationService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Notifications' }, { label: 'Preferences' }];

  loading = signal(true);
  saving = signal<string | null>(null);
  grouped = signal<GroupedPreference[]>([]);

  async ngOnInit(): Promise<void> {
    try {
      const prefs = await this.notificationService.getPreferences();
      this.grouped.set(this.buildGroups(prefs));
    } finally {
      this.loading.set(false);
    }
  }

  private buildGroups(prefs: NotificationPreference[]): GroupedPreference[] {
    const map = new Map<string, GroupedPreference>();
    for (const pref of prefs) {
      const meta = CATEGORY_LABELS[pref.category];
      if (!meta) continue;
      if (!map.has(meta.group)) map.set(meta.group, { group: meta.group, items: [] });
      map.get(meta.group)!.items.push({ category: pref.category, label: meta.label, enabled: pref.enabled });
    }
    return [...map.values()];
  }

  async toggle(category: string, enabled: boolean): Promise<void> {
    this.saving.set(category);
    this.grouped.update(groups =>
      groups.map(g => ({
        ...g,
        items: g.items.map(i => i.category === category ? { ...i, enabled } : i),
      }))
    );
    try {
      await this.notificationService.setPreference(category, enabled);
    } catch {
      this.toast.error('Could not save preference.');
      this.grouped.update(groups =>
        groups.map(g => ({
          ...g,
          items: g.items.map(i => i.category === category ? { ...i, enabled: !enabled } : i),
        }))
      );
    } finally {
      this.saving.set(null);
    }
  }
}
