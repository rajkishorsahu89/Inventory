import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { Announcement, AnnouncementService } from '../../core/announcements/announcement.service';
import { AuthService } from '../../core/auth/auth.service';
import { EntitledModulesStore } from '../../core/modules/entitled-modules.store';
import { UserPermissionsStore } from '../../core/auth/user-permissions.store';
import {
  MODULE_TONE_CLASSES,
  MODULE_TONE_TINT_CLASSES,
  ModuleDef,
  MODULES,
  ORGANIZATION_SECTION,
} from '../../core/modules/module-registry';
import { Subscription, SubscriptionService } from '../../core/organisation/subscription.service';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { StatCardComponent, StatTrend } from '../../shared/components/stat-card.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { Employee, EmployeeService } from '../../modules/hr/employees/employee.service';
import { LeaveAdminService } from '../../modules/hr/leave/leave-admin.service';
import { PayrollRunService, PayrollRunSummary } from '../../modules/payroll/runs/payroll-run.service';
import { PfProfileService } from '../../modules/payroll/benefits/pf-profile.service';
import { Review } from '../../modules/ess/ess.service';
import { ReviewCycleService } from '../../modules/hr/performance/review-cycle.service';
import { Project, ProjectService } from '../../modules/projects/project.service';
import { InventoryService } from '../../modules/inventory/inventory.service';
import { SalesService } from '../../modules/sales/sales.service';
import { PurchasingService } from '../../modules/purchasing/purchasing.service';
import { QualityService } from '../../modules/quality/quality.service';
import { FinanceService } from '../../modules/finance/finance.service';
import { ProductionService } from '../../modules/production/production.service';
import { AssetsService } from '../../modules/assets/assets.service';
import { ContractsService } from '../../modules/contracts/contracts.service';
import { MaintenanceService } from '../../modules/maintenance/maintenance.service';
import { SubscriptionsService } from '../../modules/subscriptions/subscriptions.service';
import { WorkflowsService } from '../../modules/workflows/workflows.service';

// Same five tones as the stat cards / module tiles, reused as flat hex values —
// Chart.js draws to a <canvas>, so it can't resolve the app's CSS custom
// properties (`var(--color-primary)`) the way the rest of the template does.
const CHART_PALETTE = ['#4f46e5', '#16a34a', '#7c3aed', '#d97706', '#0ea5e9', '#db2777'];

function monthLabel(month: number, year: number): string {
  return `${new Date(2000, month - 1, 1).toLocaleString('default', { month: 'short' })} ${year}`;
}

interface ComingSoonModule {
  icon: IconName;
  title: string;
}

interface Celebration {
  name: string;
  initials: string;
  type: 'birthday' | 'anniversary';
  date: Date;
  years?: number;
}

// Not built yet — shown greyed-out and non-clickable rather than left off entirely,
// so the module roadmap is honest about what's real today vs. planned, instead of
// either hiding the gap or faking a page that goes nowhere.
const COMING_SOON_MODULES: ComingSoonModule[] = [];

// A lens onto Organization settings, not an entitlement-gated module — always
// shown alongside the real modules, same as organizationSection itself, just
// with its own tile since it opens the tile-grid hub instead of the Users list.
const FRAMEWORK_TILE: ModuleDef = {
  code: 'FRAMEWORK',
  title: 'Framework',
  icon: 'settings',
  tone: 'accent',
  homeRoute: '/organisation/framework',
  navItems: [],
};

const MS_PER_DAY = 24 * 60 * 60 * 1000;

const GREETING_BY_HOUR = (hour: number): string => {
  if (hour < 12) return 'Good morning';
  if (hour < 17) return 'Good afternoon';
  return 'Good evening';
};

@Component({
  selector: 'app-desktop',
  standalone: true,
  imports: [DatePipe, RouterLink, IconComponent, StatCardComponent, BadgeComponent, BaseChartDirective],
  templateUrl: './desktop.component.html',
})
export class DesktopComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly entitledModules = inject(EntitledModulesStore);
  private readonly userPermissions = inject(UserPermissionsStore);
  private readonly announcementService = inject(AnnouncementService);
  private readonly employeeService = inject(EmployeeService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly pfProfileService = inject(PfProfileService);
  private readonly subscriptionService = inject(SubscriptionService);
  private readonly reviewCycleService = inject(ReviewCycleService);
  private readonly projectService = inject(ProjectService);
  private readonly inventoryService = inject(InventoryService);
  private readonly salesService = inject(SalesService);
  private readonly purchasingService = inject(PurchasingService);
  private readonly qualityService = inject(QualityService);
  private readonly financeService = inject(FinanceService);
  private readonly productionService = inject(ProductionService);
  private readonly assetsService = inject(AssetsService);
  private readonly contractsService = inject(ContractsService);
  private readonly maintenanceService = inject(MaintenanceService);
  private readonly subscriptionsService = inject(SubscriptionsService);
  private readonly workflowsService = inject(WorkflowsService);

  readonly comingSoonModules = COMING_SOON_MODULES;
  readonly toneClasses = MODULE_TONE_CLASSES;
  readonly tintClasses = MODULE_TONE_TINT_CLASSES;
  readonly organizationSection = ORGANIZATION_SECTION;

  readonly greeting = GREETING_BY_HOUR(new Date().getHours());

  employeeCount = signal<number | null>(null);
  activeEmployeeCount = signal<number | null>(null);
  pendingLeaveCount = signal<number | null>(null);
  latestPayrollLabel = signal('No runs yet');
  latestPayrollStatus = signal<string | null>(null);
  pfEnrolledCount = signal<number | null>(null);

  // Operational module KPIs
  invTotalProducts = signal<number | null>(null);
  invLowStock = signal<number | null>(null);
  salesOpenOrders = signal<number | null>(null);
  salesMonthlyRevenue = signal<number | null>(null);
  posPending = signal<number | null>(null);
  posUnpaidInvoices = signal<number | null>(null);
  qualityOpenInspections = signal<number | null>(null);
  qualityFailRate = signal<number | null>(null);

  // Finance / Production / Assets KPIs
  financeAccountCount = signal<number | null>(null);
  financeNetEquity = signal<number | null>(null);
  prodOpenWOs = signal<number | null>(null);
  prodInProgressWOs = signal<number | null>(null);
  assetCount = signal<number | null>(null);
  assetNetBookValue = signal<number | null>(null);

  // Add-on module KPIs
  contractsActiveCount = signal<number | null>(null);
  contractsExpiringCount = signal<number | null>(null);
  maintenanceOpenCount = signal<number | null>(null);
  maintenanceCriticalCount = signal<number | null>(null);
  maintenanceOverdueCount = signal<number | null>(null);
  subscriptionsActiveCount = signal<number | null>(null);
  subscriptionsMrr = signal<number | null>(null);
  workflowsPendingCount = signal<number | null>(null);

  // Cross-module alert signals
  arOutstanding = signal<number | null>(null);
  openInvoicesCount = signal<number | null>(null);

  formatCurrency(v: number): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(v);
  }

  compactCurrency(v: number): string {
    const abs = Math.abs(v);
    const sign = v < 0 ? '-' : '';
    const sym = '₹';
    if (abs >= 1_00_00_000) return sym + sign + (abs / 1_00_00_000).toFixed(abs >= 10_00_00_000 ? 1 : 2) + ' cr';
    if (abs >= 1_00_000)    return sym + sign + (abs / 1_00_000).toFixed(abs >= 10_00_000 ? 1 : 2) + ' L';
    if (abs >= 1_000)       return sym + sign + (abs / 1_000).toFixed(1) + 'k';
    return sym + sign + Math.round(abs).toString();
  }

  readonly alertItems = computed(() => {
    const items: { id: string; title: string; description: string; link: string; tone: string }[] = [];
    const arOut = this.arOutstanding();
    if (arOut !== null && arOut > 0) {
      items.push({ id: 'ar', title: `${this.compactCurrency(arOut)} AR Outstanding`, description: `${this.openInvoicesCount() ?? 0} unpaid invoices`, link: '/finance/reports', tone: 'warning' });
    }
    const overdueM = this.maintenanceOverdueCount();
    if (overdueM !== null && overdueM > 0) {
      items.push({ id: 'maint', title: `${overdueM} Overdue Maintenance WO${overdueM === 1 ? '' : 's'}`, description: 'Work orders past their scheduled date', link: '/maintenance/work-orders', tone: 'danger' });
    }
    const expiring = this.contractsExpiringCount();
    if (expiring !== null && expiring > 0) {
      items.push({ id: 'contracts', title: `${expiring} Contract${expiring === 1 ? '' : 's'} Expiring`, description: 'Due for renewal in the next 30 days', link: '/contracts/reports', tone: 'warning' });
    }
    const lowStock = this.invLowStock();
    if (lowStock !== null && lowStock > 0) {
      items.push({ id: 'stock', title: `${lowStock} Low Stock Item${lowStock === 1 ? '' : 's'}`, description: 'Products below reorder level', link: '/inventory/products', tone: 'warning' });
    }
    return items;
  });

  readonly hasInventoryModule = computed(() => this.entitledModules.modules().some(m => m.code === 'INVENTORY'));
  readonly hasSalesModule = computed(() => this.entitledModules.modules().some(m => m.code === 'SALES'));
  readonly hasPurchasingModule = computed(() => this.entitledModules.modules().some(m => m.code === 'PURCHASING'));
  readonly hasQualityModule = computed(() => this.entitledModules.modules().some(m => m.code === 'QUALITY'));
  readonly hasOperationalModules = computed(() =>
    this.hasInventoryModule() || this.hasSalesModule() || this.hasPurchasingModule() || this.hasQualityModule()
  );
  readonly hasFinanceModule = computed(() => this.entitledModules.modules().some(m => m.code === 'FINANCE'));
  readonly hasProductionModule = computed(() => this.entitledModules.modules().some(m => m.code === 'PRODUCTION'));
  readonly hasAssetsModule = computed(() => this.entitledModules.modules().some(m => m.code === 'ASSETS'));
  readonly hasFinancialModules = computed(() => this.hasFinanceModule() || this.hasProductionModule() || this.hasAssetsModule());
  readonly hasContractsModule = computed(() => this.entitledModules.modules().some(m => m.code === 'CONTRACTS'));
  readonly hasMaintenanceModule = computed(() => this.entitledModules.modules().some(m => m.code === 'MAINTENANCE'));
  readonly hasSubscriptionsModule = computed(() => this.entitledModules.modules().some(m => m.code === 'SUBSCRIPTIONS'));
  readonly hasWorkflowsModule = computed(() => this.entitledModules.modules().some(m => m.code === 'WORKFLOWS'));
  readonly hasAddOnModules = computed(() =>
    this.hasContractsModule() || this.hasMaintenanceModule() || this.hasSubscriptionsModule() || this.hasWorkflowsModule()
  );

  subscription = signal<Subscription | null>(null);
  bannerDismissed = signal(false);
  announcements = signal<Announcement[]>([]);
  showAnnouncementPanel = signal(false);
  reviews = signal<Review[]>([]);
  private readonly projects = signal<Project[]>([]);

  // Raw lists, kept alongside the derived counts above — the counts feed the stat
  // cards, these feed the two charts below, which need the full breakdown rather
  // than a single aggregate number.
  private readonly employees = signal<Employee[]>([]);
  private readonly payrollRuns = signal<PayrollRunSummary[]>([]);

  trialDaysRemaining = computed(() => {
    const sub = this.subscription();
    if (!sub?.trialEndsAt) return 0;
    return Math.max(0, Math.ceil((new Date(sub.trialEndsAt).getTime() - Date.now()) / MS_PER_DAY));
  });

  // Builds the desktop module grid. Uses MODULES from the registry (which carries
  // requiresPermission) cross-referenced against the org's entitled modules.
  // Admins (User.Manage) see all entitled modules; non-admins see only those with
  // an explicit requiresPermission they hold — ungated modules are admin-only.
  readonly modules = computed<ModuleDef[]>(() => {
    const isAdmin = this.userPermissions.hasPermission('User.Manage');
    return [
      ...MODULES.filter(
        (m) =>
          this.entitledModules.modules().some((e) => e.code === m.code) &&
          (isAdmin || (!!m.requiresPermission && this.userPermissions.hasPermission(m.requiresPermission))),
      ),
      this.organizationSection,
      FRAMEWORK_TILE,
    ];
  });

  readonly hasProjectsModule = computed(() => this.entitledModules.modules().some((m) => m.code === 'PROJECTS'));
  readonly activeProjects = computed(() => this.projects().filter((p) => p.status === 'InProgress'));
  readonly overdueProjects = computed(() => {
    const today = new Date(); today.setHours(0, 0, 0, 0);
    return this.projects().filter((p) => p.status !== 'Completed' && p.endDate && new Date(p.endDate) < today);
  });

  readonly newJoinersThisMonth = computed(() => {
    const now = new Date();
    return this.employees().filter(e => {
      const d = new Date(e.dateOfJoining);
      return d.getFullYear() === now.getFullYear() && d.getMonth() === now.getMonth();
    });
  });

  readonly upcomingCelebrations = computed((): Celebration[] => {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const cutoff = new Date(today);
    cutoff.setDate(cutoff.getDate() + 7);
    const events: Celebration[] = [];
    for (const e of this.employees()) {
      const fullName = `${e.firstName} ${e.lastName}`;
      const initials = `${e.firstName[0] ?? ''}${e.lastName[0] ?? ''}`.toUpperCase();
      if (e.dateOfBirth) {
        const dob = new Date(e.dateOfBirth);
        const thisYearBday = new Date(today.getFullYear(), dob.getMonth(), dob.getDate());
        if (thisYearBday >= today && thisYearBday <= cutoff) {
          events.push({ name: fullName, initials, type: 'birthday', date: thisYearBday });
        }
      }
      const doj = new Date(e.dateOfJoining);
      const years = today.getFullYear() - doj.getFullYear();
      if (years > 0) {
        const anniversary = new Date(today.getFullYear(), doj.getMonth(), doj.getDate());
        if (anniversary >= today && anniversary <= cutoff) {
          events.push({ name: fullName, initials, type: 'anniversary', date: anniversary, years });
        }
      }
    }
    return events.sort((a, b) => a.date.getTime() - b.date.getTime());
  });

  readonly openReviewCycle = computed(() => {
    const allReviews = this.reviews();
    if (allReviews.length === 0) return null;
    const cycleMap = new Map<string, Review[]>();
    for (const r of allReviews) {
      const key = `${r.periodStart}__${r.periodEnd}`;
      const list = cycleMap.get(key) ?? [];
      list.push(r);
      cycleMap.set(key, list);
    }
    const openCycles = [...cycleMap.values()]
      .filter(list => list.some(r => r.status === 'Draft'))
      .sort((a, b) => new Date(b[0].periodEnd).getTime() - new Date(a[0].periodEnd).getTime());
    if (openCycles.length === 0) return null;
    const latest = openCycles[0];
    return {
      periodEnd: latest[0].periodEnd,
      pendingCount: latest.filter(r => r.status === 'Draft').length,
      totalCount: latest.length,
    };
  });

  readonly hasPayrollHistory = computed(() => this.payrollRuns().length > 0);
  readonly hasDepartmentData = computed(() => this.employees().length > 0);

  // Last 6 runs, oldest first, so the bar chart reads left-to-right chronologically
  // like the reference dashboards' income/expense trend — the API already returns
  // newest-first (see latestPayrollLabel above), so this reverses after slicing.
  readonly payrollChartData = computed<ChartData<'bar'>>(() => {
    const runs = [...this.payrollRuns()].slice(0, 6).reverse();
    return {
      labels: runs.map((r) => monthLabel(r.payPeriodMonth, r.payPeriodYear)),
      datasets: [
        {
          label: 'Net pay',
          data: runs.map((r) => r.totalNetPay),
          backgroundColor: CHART_PALETTE[0],
          borderRadius: 6,
          maxBarThickness: 36,
        },
      ],
    };
  });

  readonly payrollChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: { callbacks: { label: (ctx) => `₹${Number(ctx.parsed.y).toLocaleString('en-IN')}` } },
    },
    scales: {
      y: { ticks: { callback: (v) => `₹${(Number(v) / 1000).toLocaleString('en-IN')}k` }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
      x: { grid: { display: false } },
    },
  };

  // Every employee (Active or not) attributed to a department, or "Unassigned" if
  // they have none set yet — an org mid-way through setting up its department
  // structure shouldn't make its own headcount chart silently drop people.
  readonly departmentChartData = computed<ChartData<'doughnut'>>(() => {
    const counts = new Map<string, number>();
    for (const employee of this.employees()) {
      const key = employee.departmentName ?? 'Unassigned';
      counts.set(key, (counts.get(key) ?? 0) + 1);
    }
    const entries = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: entries.map(([name]) => name),
      datasets: [
        {
          data: entries.map(([, count]) => count),
          backgroundColor: entries.map((_, i) => CHART_PALETTE[i % CHART_PALETTE.length]),
          borderWidth: 0,
          hoverOffset: 6,
        },
      ],
    };
  });

  readonly doughnutChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } },
    },
  };

  employeeTrend = computed<StatTrend>(() => {
    const active = this.activeEmployeeCount();
    if (active === null) return { text: '—', tone: 'flat' };
    return { text: `${active} active`, tone: active > 0 ? 'up' : 'flat' };
  });

  leaveTrend = computed<StatTrend>(() => {
    const pending = this.pendingLeaveCount();
    if (!pending) return { text: 'All caught up', tone: 'flat' };
    return { text: `${pending} awaiting review`, tone: 'warning' };
  });

  payrollTrend = computed<StatTrend | null>(() => {
    const status = this.latestPayrollStatus();
    if (!status) return null;
    return status === 'Completed' ? { text: 'Completed', tone: 'up' } : { text: 'Draft', tone: 'warning' };
  });

  pfTrend = computed<StatTrend>(() => {
    const enrolled = this.pfEnrolledCount();
    const total = this.employeeCount();
    if (enrolled === null || !total) return { text: '—', tone: 'flat' };
    const pct = Math.round((enrolled / total) * 100);
    return { text: `${pct}% coverage`, tone: pct === 100 ? 'up' : 'warning' };
  });

  async ngOnInit(): Promise<void> {
    const [employees, pendingLeave, payrollRuns, pfProfiles, subscription, , , announcements, reviews, projects] = await Promise.allSettled([
      this.employeeService.getAll(),
      this.leaveAdminService.getPending(),
      this.payrollRunService.getAll(),
      this.pfProfileService.getAll(),
      this.subscriptionService.getSubscription(),
      this.entitledModules.ensureLoaded(),
      this.userPermissions.ensureLoaded(),
      this.announcementService.getActive(),
      this.reviewCycleService.getAll(),
      this.projectService.getAll(),
    ]);

    if (employees.status === 'fulfilled') {
      this.employees.set(employees.value);
      this.employeeCount.set(employees.value.length);
      this.activeEmployeeCount.set(employees.value.filter((e) => e.status === 'Active').length);
    }
    if (pendingLeave.status === 'fulfilled') this.pendingLeaveCount.set(pendingLeave.value.length);
    if (pfProfiles.status === 'fulfilled') this.pfEnrolledCount.set(pfProfiles.value.length);
    if (payrollRuns.status === 'fulfilled' && payrollRuns.value.length > 0) {
      this.payrollRuns.set(payrollRuns.value);
      const latest = payrollRuns.value[0];
      this.latestPayrollLabel.set(monthLabel(latest.payPeriodMonth, latest.payPeriodYear));
      this.latestPayrollStatus.set(latest.status);
    }
    if (subscription.status === 'fulfilled') this.subscription.set(subscription.value);
    if (announcements.status === 'fulfilled') this.announcements.set(announcements.value);
    if (reviews.status === 'fulfilled') this.reviews.set(reviews.value);
    if (projects.status === 'fulfilled') this.projects.set(projects.value);

    // Load operational KPIs — each guarded so a 403 (module not entitled) doesn't break the page
    const [invProducts, salesOrders, salesInvoices, poOrders, poInvoices, qualInspections] = await Promise.allSettled([
      this.inventoryService.getAll(),
      this.salesService.getOrders(),
      this.salesService.getInvoices(),
      this.purchasingService.getOrders(),
      this.purchasingService.getInvoices(),
      this.qualityService.getInspections(),
    ]);

    if (invProducts.status === 'fulfilled') {
      this.invTotalProducts.set(invProducts.value.length);
      this.invLowStock.set(invProducts.value.filter(p => p.currentStock <= p.reorderLevel && p.isActive).length);
    }
    if (salesOrders.status === 'fulfilled') {
      this.salesOpenOrders.set(salesOrders.value.filter(o => o.status !== 'Cancelled' && o.status !== 'Fulfilled').length);
      const now = new Date(); const month = now.getMonth(); const year = now.getFullYear();
      const monthlyRevenue = salesOrders.value
        .filter(o => { const d = new Date(o.orderDate); return d.getMonth() === month && d.getFullYear() === year; })
        .flatMap(o => o.lines).reduce((s, l) => s + l.qty * l.unitPrice, 0);
      this.salesMonthlyRevenue.set(monthlyRevenue);
    }
    if (salesInvoices.status === 'fulfilled') {
      const unpaid = salesInvoices.value.filter(i => i.status !== 'Paid');
      this.openInvoicesCount.set(unpaid.length);
      this.arOutstanding.set(unpaid.reduce((s, i) => s + (i.totalAmount - i.amountPaid), 0));
    }
    if (poOrders.status === 'fulfilled') {
      this.posPending.set(poOrders.value.filter(o => o.status === 'Draft' || o.status === 'Submitted').length);
    }
    if (poInvoices.status === 'fulfilled') {
      this.posUnpaidInvoices.set(poInvoices.value.filter(i => i.status !== 'Paid').length);
    }
    if (qualInspections.status === 'fulfilled') {
      this.qualityOpenInspections.set(qualInspections.value.filter(i => i.status === 'Open').length);
      const total = qualInspections.value.length;
      const closed = qualInspections.value.filter(i => i.status === 'Closed').length;
      this.qualityFailRate.set(total > 0 ? Math.round((closed / total) * 100) : 0);
    }

    // Finance / Production / Assets KPIs — each guarded against 403 (module not entitled)
    const [financeAccounts, prodWorkOrders, assetsList] = await Promise.allSettled([
      this.financeService.getAccounts(),
      this.productionService.getWorkOrders(),
      this.assetsService.getAssets(),
    ]);

    if (financeAccounts.status === 'fulfilled') {
      this.financeAccountCount.set(financeAccounts.value.filter(a => a.isActive).length);
      const assetBal = financeAccounts.value.filter(a => a.type === 'Asset').reduce((s, a) => s + a.balance, 0);
      const liabBal = financeAccounts.value.filter(a => a.type === 'Liability').reduce((s, a) => s + a.balance, 0);
      this.financeNetEquity.set(assetBal - liabBal);
    }
    if (prodWorkOrders.status === 'fulfilled') {
      this.prodOpenWOs.set(prodWorkOrders.value.filter(w => w.status === 'Draft' || w.status === 'InProgress').length);
      this.prodInProgressWOs.set(prodWorkOrders.value.filter(w => w.status === 'InProgress').length);
    }
    if (assetsList.status === 'fulfilled') {
      const active = assetsList.value.filter(a => a.status === 'Active');
      this.assetCount.set(active.length);
      this.assetNetBookValue.set(active.reduce((s, a) => s + a.currentValue, 0));
    }

    // Add-on module KPIs — each guarded against 403 (module not entitled)
    const [contracts, maintenanceWOs, subscriptionsList, workflowsPending] = await Promise.allSettled([
      this.contractsService.getAll(),
      this.maintenanceService.getWorkOrders(),
      this.subscriptionsService.getSubscriptions(),
      this.workflowsService.getPending('current'),
    ]);

    if (contracts.status === 'fulfilled') {
      const active = contracts.value.filter(c => c.status === 'Active');
      this.contractsActiveCount.set(active.length);
      const in30 = new Date(Date.now() + 30 * 24 * 60 * 60 * 1000);
      this.contractsExpiringCount.set(active.filter(c => c.endDate && new Date(c.endDate) <= in30).length);
    }
    if (maintenanceWOs.status === 'fulfilled') {
      const open = maintenanceWOs.value.filter(w => w.status !== 'Completed' && w.status !== 'Cancelled');
      this.maintenanceOpenCount.set(open.length);
      this.maintenanceCriticalCount.set(open.filter(w => w.priority === 'Critical').length);
      const today = new Date().toISOString().slice(0, 10);
      this.maintenanceOverdueCount.set(open.filter(w => w.dueDate && w.dueDate < today).length);
    }
    if (subscriptionsList.status === 'fulfilled') {
      const active = subscriptionsList.value.filter(s => s.status === 'Active');
      this.subscriptionsActiveCount.set(active.length);
      this.subscriptionsMrr.set(active.reduce((sum, s) => {
        return sum + (s.billingCycle === 'Annual' ? s.price / 12 : s.price);
      }, 0));
    }
    if (workflowsPending.status === 'fulfilled') {
      this.workflowsPendingCount.set(workflowsPending.value.length);
    }
  }

  dismissBanner(): void {
    this.bannerDismissed.set(true);
  }

  tileClasses(module: ModuleDef): string {
    return `flex size-9 shrink-0 items-center justify-center rounded-xl ${this.tintClasses[module.tone]}`;
  }

  tileLargeClasses(module: ModuleDef): string {
    return `flex size-12 shrink-0 items-center justify-center rounded-2xl ${this.tintClasses[module.tone]}`;
  }

  joinerColor(name: string): string {
    const palette = ['bg-primary', 'bg-accent', 'bg-success', 'bg-warning', 'bg-danger'];
    let h = 0;
    for (const ch of name) h = ch.charCodeAt(0) + ((h << 5) - h);
    return palette[Math.abs(h) % palette.length];
  }
}
