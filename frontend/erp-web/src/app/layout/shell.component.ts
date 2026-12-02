import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { AuthService } from '../core/auth/auth.service';
import { AccountService, UserProfile } from '../core/auth/account.service';
import { AiFeatureService } from '../core/ai-report/ai-feature.service';
import { AiReportRegistry } from '../core/ai-report/ai-report.registry';
import { EntitledModulesStore } from '../core/modules/entitled-modules.store';
import { UserPermissionsStore } from '../core/auth/user-permissions.store';
import { findModuleForUrl, MODULE_TONE_CLASSES, ModuleDef, ModuleNavItem, ORGANIZATION_SECTION } from '../core/modules/module-registry';
import { AppNotification, NotificationAction, NotificationService } from '../core/notifications/notification.service';
import { ButtonComponent } from '../shared/components/button.component';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../core/api/api.config';
import { NotificationsHubService } from '../core/notifications/notifications-hub.service';
import { ThemeService } from '../core/theme/theme.service';
import { ToastService } from '../core/toast/toast.service';
import { OrgCurrencyService } from '../core/organisation/org-currency.service';
import { OrganisationProfileService } from '../modules/organisation/organisation-profile/organisation-profile.service';
import { AiReportPanelComponent } from '../shared/components/ai-report-panel.component';
import { IconComponent } from '../shared/components/icon.component';
import { GlobalSearchStore } from '../core/search/global-search.store';
import { GlobalSearchComponent } from './global-search.component';
import { GlobalSearchPaletteComponent } from './global-search-palette.component';
import { InboxStateService } from '../modules/crm/inbox/inbox-state.service';
import { CrmFollowUpStore } from '../modules/crm/follow-ups/crm-follow-up.store';
import { InventoryAlertStore } from '../modules/inventory/inventory-alert.store';
import { ActivityTrackerService } from '../modules/hr/activity/activity-tracker.service';
import { ContractApprovalsStateService } from '../modules/contracts/contract-approvals-state.service';

const NOTIFICATION_POLL_INTERVAL_MS = 60_000;
const SIDEBAR_COLLAPSED_KEY = 'sidebar_collapsed';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [DatePipe, RouterOutlet, RouterLink, RouterLinkActive, AiReportPanelComponent, IconComponent, GlobalSearchComponent, GlobalSearchPaletteComponent, ButtonComponent],
  templateUrl: './shell.component.html',
})
export class ShellComponent implements OnInit, OnDestroy {
  protected readonly auth = inject(AuthService);
  protected readonly theme = inject(ThemeService);
  protected readonly globalSearch = inject(GlobalSearchStore);
  protected readonly aiFeature = inject(AiFeatureService);
  protected readonly aiRegistry = inject(AiReportRegistry);

  showAiPanel = signal(false);

  // True only for admins when the current module has a registered AI provider AND is enabled.
  // Employees don't see the AI report panel — it's an admin/power-user feature.
  protected readonly showAiButton = computed(() => {
    const mod = this.currentModule();
    const moduleCode = mod?.code ?? '';
    const aiId = mod?.aiModuleId ?? moduleCode;
    return (
      this.userPermissions.hasPermission('User.Manage') &&
      this.aiFeature.isEnabled() &&
      !!this.aiRegistry.get(aiId) &&
      this.aiFeature.isModuleEnabled(moduleCode)
    );
  });
  protected readonly entitledModules = inject(EntitledModulesStore);
  protected readonly userPermissions = inject(UserPermissionsStore);
  private readonly notificationService = inject(NotificationService);
  private readonly notificationsHub = inject(NotificationsHubService);
  private readonly http = inject(HttpClient);
  private readonly accountService = inject(AccountService);
  private readonly organisationProfileService = inject(OrganisationProfileService);
  private readonly orgCurrency = inject(OrgCurrencyService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly routerSub: Subscription;
  private notificationPoll?: ReturnType<typeof setInterval>;
  private hubUnsubscribe?: () => void;

  private readonly currentUrl = signal(this.router.url);
  protected readonly currentModule = computed(() => findModuleForUrl(this.currentUrl()));
  protected readonly toneClasses = MODULE_TONE_CLASSES;
  protected readonly organizationSection = ORGANIZATION_SECTION;

  protected readonly visibleModules = computed(() =>
    this.entitledModules.modules().filter(m =>
      !m.requiresPermission || this.userPermissions.hasPermission(m.requiresPermission)
    )
  );

  userProfile = signal<UserProfile | null>(null);
  readonly userInitials = computed(() => {
    const p = this.userProfile();
    if (!p) return '?';
    return ((p.firstName[0] ?? '') + (p.lastName[0] ?? '')).toUpperCase();
  });
  readonly userFullName = computed(() => {
    const p = this.userProfile();
    return p ? `${p.firstName} ${p.lastName}` : '';
  });


  profileMenuOpen = signal(false);
  switcherOpen = signal(false);

  // Persisted like theme — read synchronously at construction so the sidebar
  // doesn't render wide then immediately snap narrow on every page load.
  sidebarCollapsed = signal(localStorage.getItem(SIDEBAR_COLLAPSED_KEY) === 'true');
  mobileMenuOpen = signal(false);

  readonly sidebarCls = computed(() => {
    const base = 'flex-col border-r border-sidebar-border bg-sidebar-bg print:hidden';
    if (this.mobileMenuOpen()) {
      return `fixed inset-y-0 left-0 z-50 flex w-64 ${base}`;
    }
    const widthCls = this.sidebarCollapsed() ? 'lg:w-20' : 'lg:w-64';
    return `hidden lg:relative lg:flex ${widthCls} transition-[width] duration-200 ease-out ${base}`;
  });

  readonly inboxState = inject(InboxStateService);
  readonly crmFollowUp = inject(CrmFollowUpStore);
  readonly inventoryAlerts = inject(InventoryAlertStore);
  readonly contractApprovals = inject(ContractApprovalsStateService);
  private readonly activityTracker = inject(ActivityTrackerService);

  notificationsOpen = signal(false);
  notifications = signal<AppNotification[]>([]);
  notificationsTake = 30;
  hasMoreNotifications = signal(false);
  unreadCount = signal(0);
  organisationLogoUrl = signal<string | null>(null);
  actedNotifications = signal<Map<string, string>>(new Map());
  batchStatuses = signal<Record<string, string>>({});
  contractStatuses = signal<Record<string, string>>({});
  transferStatuses = signal<Record<string, string>>({});

  constructor() {
    this.routerSub = this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe((event) => {
        this.currentUrl.set(event.urlAfterRedirects);
        this.mobileMenuOpen.set(false);
      });
  }

  async ngOnInit(): Promise<void> {
    this.aiFeature.load();

    try {
      await Promise.all([
        this.entitledModules.ensureLoaded(),
        this.userPermissions.ensureLoaded(),
      ]);
    } catch {
      this.toast.error('Could not load your modules — check your connection and refresh.');
    }

    await this.refreshUnreadCount();
    // Poll as fallback; SignalR push will also increment the badge in real-time
    this.notificationPoll = setInterval(() => this.refreshUnreadCount(), NOTIFICATION_POLL_INTERVAL_MS);
    this.notificationsHub.start().then(() => {
      this.hubUnsubscribe = this.notificationsHub.onNewNotification((notification) => {
        this.unreadCount.update(c => c + 1);
        this.toast.info(notification.title);
        if (this.notificationsOpen()) {
          this.notifications.update(list => [{ ...notification, isRead: false }, ...list]);
        }
      });
    });

    // Best-effort — a missing/unreadable profile just keeps the generic building
    // icon in the header instead of breaking the shell.
    try {
      const profile = await this.organisationProfileService.get();
      this.organisationLogoUrl.set(profile.logoUrl);
      this.orgCurrency.set(profile.currency);
    } catch {
      this.organisationLogoUrl.set(null);
    }

    try {
      this.userProfile.set(await this.accountService.getProfile());
    } catch {
      // Non-critical — the dropdown still renders with initials fallback '?'
    }

    this.inventoryAlerts.load();
    if (this.userPermissions.hasPermission('Contract.View')) this.contractApprovals.load();
    this.crmFollowUp.load();
    this.activityTracker.start();
  }

  ngOnDestroy(): void {
    this.routerSub.unsubscribe();
    if (this.notificationPoll) clearInterval(this.notificationPoll);
    this.hubUnsubscribe?.();
    this.notificationsHub.stop();
    this.activityTracker.stop();
  }

  private async refreshUnreadCount(): Promise<void> {
    try {
      this.unreadCount.set(await this.notificationService.getUnreadCount());
    } catch {
      // Silent — a failed background poll shouldn't interrupt whatever the user is doing.
    }
  }

  async toggleNotifications(): Promise<void> {
    this.notificationsOpen.update((open) => !open);
    if (this.notificationsOpen()) {
      this.notificationsTake = 30;
      await this.loadNotifications();
    }
  }

  private async loadNotifications(): Promise<void> {
    const notifications = await this.notificationService.getRecent(this.notificationsTake);
    this.notifications.set(notifications);
    this.hasMoreNotifications.set(notifications.length === this.notificationsTake);
    await this.enrichBatchStatuses(notifications);
  }

  async loadMoreNotifications(): Promise<void> {
    this.notificationsTake += 20;
    await this.loadNotifications();
  }

  private async enrichBatchStatuses(notifications: AppNotification[]): Promise<void> {
    const actionPattern = /\/adjustment-batches\/([0-9a-f-]{36})\//i;
    const linkPattern = /[?&]batch=([0-9a-f-]{36})/i;
    const ids = new Set<string>();
    for (const n of notifications) {
      for (const a of n.actions ?? []) {
        const m = (a.postUrl ?? '').match(actionPattern);
        if (m) ids.add(m[1]);
      }
      const lm = (n.link ?? '').match(linkPattern);
      if (lm) ids.add(lm[1]);
    }
    if (ids.size > 0) {
      try {
        const statuses = await firstValueFrom(
          this.http.get<Record<string, string>>(`${API_BASE_URL}/api/inventory/adjustment-batches/statuses?ids=${[...ids].join(',')}`)
        );
        this.batchStatuses.set(statuses);
      } catch { /* non-critical */ }
    }

    // Check contract approval statuses so stale Approve/Reject buttons are hidden
    const contractPattern = /[?&]contract=([0-9a-f-]{36})/i;
    const contractIds = new Set<string>();
    for (const n of notifications) {
      for (const a of n.actions ?? []) {
        const m = (a.link ?? '').match(contractPattern);
        if (m) contractIds.add(m[1]);
      }
    }
    if (contractIds.size > 0) {
      try {
        const statuses = await firstValueFrom(
          this.http.get<Record<string, string>>(`${API_BASE_URL}/api/contract-approvals/statuses?ids=${[...contractIds].join(',')}`)
        );
        this.contractStatuses.set(statuses);
      } catch { /* non-critical */ }
    }

    // Check asset transfer statuses so stale Approve/Reject buttons are hidden
    const transferPattern = /\/assets\/transfers\/([0-9a-f-]{36})\/approve/i;
    const transferIds = new Set<string>();
    for (const n of notifications) {
      for (const a of n.actions ?? []) {
        const m = (a.postUrl ?? '').match(transferPattern);
        if (m) transferIds.add(m[1]);
      }
    }
    if (transferIds.size > 0) {
      try {
        const statuses = await firstValueFrom(
          this.http.get<Record<string, string>>(`${API_BASE_URL}/api/assets/transfers/statuses?ids=${[...transferIds].join(',')}`)
        );
        this.transferStatuses.set(statuses);
      } catch { /* non-critical */ }
    }
  }

  batchStatusForNotification(notification: AppNotification): string | null {
    const actionPattern = /\/adjustment-batches\/([0-9a-f-]{36})\//i;
    const linkPattern = /[?&]batch=([0-9a-f-]{36})/i;
    const tryBatchId = (id: string) => {
      const s = this.batchStatuses()[id.toLowerCase()] ?? this.batchStatuses()[id];
      return (s && s !== 'PendingApproval') ? s : null;
    };
    for (const a of notification.actions ?? []) {
      const m = (a.postUrl ?? '').match(actionPattern);
      if (m) { const s = tryBatchId(m[1]); if (s) return s; }
    }
    const lm = (notification.link ?? '').match(linkPattern);
    if (lm) { const s = tryBatchId(lm[1]); if (s) return s; }

    // Check contract approval status (hides stale Approve/Reject buttons)
    const contractPattern = /[?&]contract=([0-9a-f-]{36})/i;
    for (const a of notification.actions ?? []) {
      const m = (a.link ?? '').match(contractPattern);
      if (m) {
        const s = this.contractStatuses()[m[1].toLowerCase()] ?? this.contractStatuses()[m[1]];
        if (s && s !== 'Pending') return s;
      }
    }

    // Check asset transfer status (hides stale Approve/Reject buttons)
    const transferPattern = /\/assets\/transfers\/([0-9a-f-]{36})\/approve/i;
    for (const a of notification.actions ?? []) {
      const m = (a.postUrl ?? '').match(transferPattern);
      if (m) {
        const s = this.transferStatuses()[m[1].toLowerCase()] ?? this.transferStatuses()[m[1]];
        if (s && s !== 'Pending') return s;
      }
    }

    return this.notifStatusFromTitle(notification.title);
  }

  private static readonly CATEGORY_LABELS: Record<string, string> = {
    LeaveDecision: 'Leave', Recruitment: 'Recruitment', DeviceAlert: 'Device',
    ReviewReady: 'Review', GrievanceDecision: 'Grievance', SalaryRevisionDecision: 'Payroll',
    SurveyPublished: 'Survey', Announcement: 'Announcement', LowStock: 'Inventory',
    NewSalesOrder: 'Sales', QuotationAccepted: 'Sales', PurchaseOrderApproved: 'Purchasing',
    RfqReceived: 'Purchasing', StockTransferCompleted: 'Inventory', InspectionFailed: 'Quality',
    CorrectiveActionOverdue: 'Quality', WorkOrderCompleted: 'Production', AssetDueForDepreciation: 'Assets',
    ContractApprovalRequested: 'Contracts', ShiftRotaAssigned: 'HR', TaxDeclarationWindowOpened: 'Payroll',
    ProofDocumentReviewDecision: 'Payroll', WorkflowApprovalRequested: 'Workflow',
    WorkflowDecision: 'Workflow', StockAdjustmentApprovalRequested: 'Inventory',
    TicketAssigned: 'CRM', NoticePeriodStarted: 'HR', AssetTransferApprovalRequested: 'Assets',
    SubscriptionTicketRaised: 'Subscriptions', ScheduledReportDelivered: 'Reports',
  };

  notifCategoryLabel(category: string): string {
    return ShellComponent.CATEGORY_LABELS[category] ?? category;
  }

  notifStatusFromTitle(title: string): string | null {
    if (/\bApproved\b/i.test(title)) return 'Approved';
    if (/\bRejected\b/i.test(title)) return 'Rejected';
    return null;
  }

  closeNotifications(): void {
    this.notificationsOpen.set(false);
  }

  async openNotification(notification: AppNotification): Promise<void> {
    if (!notification.isRead) {
      await this.notificationService.markRead(notification.id);
      this.notifications.update((list) => list.map((n) => (n.id === notification.id ? { ...n, isRead: true } : n)));
      this.unreadCount.update((count) => Math.max(0, count - 1));
    }
    this.closeNotifications();
    if (notification.link) this.router.navigateByUrl(notification.link);
  }

  async runNotificationAction(notification: AppNotification, action: NotificationAction): Promise<void> {
    // Mark read first
    if (!notification.isRead) {
      await this.notificationService.markRead(notification.id);
      this.notifications.update(list => list.map(n => n.id === notification.id ? { ...n, isRead: true } : n));
      this.unreadCount.update(c => Math.max(0, c - 1));
    }
    if (action.postUrl) {
      try {
        await firstValueFrom(this.http.post(`${API_BASE_URL}${action.postUrl}`, {}));
        this.actedNotifications.update(m => { const c = new Map(m); c.set(notification.id, action.label); return c; });
        this.toast.success(`${action.label} successful.`);
        this.closeNotifications();
      } catch {
        this.toast.error(`${action.label} failed. Please try from the approvals page.`);
      }
    } else if (action.link) {
      this.closeNotifications();
      this.router.navigateByUrl(action.link);
    }
  }

  actedStatus(id: string): string | null {
    return this.actedNotifications().get(id) ?? null;
  }

  async markAllNotificationsRead(): Promise<void> {
    await this.notificationService.markAllRead();
    this.notifications.update((list) => list.map((n) => ({ ...n, isRead: true })));
    this.unreadCount.set(0);
  }

  toggleSwitcher(): void {
    this.switcherOpen.update((open) => !open);
  }

  closeSwitcher(): void {
    this.switcherOpen.set(false);
  }

  toggleSidebar(): void {
    this.sidebarCollapsed.update((collapsed) => !collapsed);
    localStorage.setItem(SIDEBAR_COLLAPSED_KEY, String(this.sidebarCollapsed()));
    // Collapsing while the switcher popover is open would leave it anchored
    // to a header that just shrank out from under it.
    this.closeSwitcher();
  }

  goToDesktop(): void {
    this.closeSwitcher();
    this.router.navigate(['/desktop']);
  }

  goToModule(module: ModuleDef): void {
    this.closeSwitcher();
    this.router.navigate([module.homeRoute]);
  }

  goToOrganization(): void {
    this.closeSwitcher();
    this.router.navigate([ORGANIZATION_SECTION.homeRoute]);
  }

  // Filters nav items by org entitlement (requiresModule) and user permission (requiresPermission).
  visibleNavItems(items: ModuleNavItem[]): ModuleNavItem[] {
    return items.filter(
      (item) =>
        (!item.requiresModule || this.entitledModules.modules().some((m) => m.code === item.requiresModule)) &&
        (!item.requiresPermission || this.userPermissions.hasPermission(item.requiresPermission)),
    );
  }

  moduleIconClasses(module: ModuleDef): string {
    return `flex size-8 shrink-0 items-center justify-center rounded-lg text-white ${MODULE_TONE_CLASSES[module.tone]}`;
  }

  toggleProfileMenu(): void {
    this.profileMenuOpen.update((open) => !open);
  }

  closeProfileMenu(): void {
    this.profileMenuOpen.set(false);
  }

  openSettings(): void {
    this.closeProfileMenu();
    this.router.navigate(['/account/security']);
  }

  toggleTheme(): void {
    this.theme.toggle();
  }

  logout(): void {
    this.auth.logout();
    this.entitledModules.invalidate();
    this.userPermissions.invalidate();
    this.closeProfileMenu();
    this.closeSwitcher();
    this.router.navigate(['/login']);
  }
}
