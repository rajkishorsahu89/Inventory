import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Announcement, AnnouncementService } from '../../core/announcements/announcement.service';
import { AuthService } from '../../core/auth/auth.service';
import { EntitledModulesStore } from '../../core/modules/entitled-modules.store';
import {
  MODULE_TONE_CLASSES,
  MODULE_TONE_TINT_CLASSES,
  ModuleDef,
  ORGANIZATION_SECTION,
} from '../../core/modules/module-registry';
import { Subscription, SubscriptionService } from '../../core/organisation/subscription.service';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { StatCardComponent, StatTrend } from '../../shared/components/stat-card.component';
import { EmployeeService } from '../../modules/hr/employees/employee.service';
import { LeaveAdminService } from '../../modules/hr/leave/leave-admin.service';
import { PayrollRunService } from '../../modules/payroll/runs/payroll-run.service';
import { PfProfileService } from '../../modules/payroll/benefits/pf-profile.service';

interface ComingSoonModule {
  icon: IconName;
  title: string;
}

// Not built yet — shown greyed-out and non-clickable rather than left off entirely,
// so the module roadmap is honest about what's real today vs. planned, instead of
// either hiding the gap or faking a page that goes nowhere.
const COMING_SOON_MODULES: ComingSoonModule[] = [
  { icon: 'building', title: 'Assets' },
  { icon: 'settings', title: 'Manufacturing' },
  { icon: 'file-text', title: 'Buying' },
  { icon: 'clipboard-list', title: 'Selling' },
  { icon: 'inbox', title: 'Stock' },
  { icon: 'shield-check', title: 'Quality' },
  { icon: 'wallet', title: 'Accounting' },
];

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
  imports: [RouterLink, IconComponent, StatCardComponent],
  templateUrl: './desktop.component.html',
})
export class DesktopComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly entitledModules = inject(EntitledModulesStore);
  private readonly announcementService = inject(AnnouncementService);
  private readonly employeeService = inject(EmployeeService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly pfProfileService = inject(PfProfileService);
  private readonly subscriptionService = inject(SubscriptionService);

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

  subscription = signal<Subscription | null>(null);
  bannerDismissed = signal(false);
  announcements = signal<Announcement[]>([]);

  trialDaysRemaining = computed(() => {
    const sub = this.subscription();
    if (!sub?.trialEndsAt) return 0;
    return Math.max(0, Math.ceil((new Date(sub.trialEndsAt).getTime() - Date.now()) / MS_PER_DAY));
  });

  readonly modules = computed<ModuleDef[]>(() => [...this.entitledModules.modules(), this.organizationSection, FRAMEWORK_TILE]);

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
    const [employees, pendingLeave, payrollRuns, pfProfiles, subscription, , announcements] = await Promise.allSettled([
      this.employeeService.getAll(),
      this.leaveAdminService.getPending(),
      this.payrollRunService.getAll(),
      this.pfProfileService.getAll(),
      this.subscriptionService.getSubscription(),
      this.entitledModules.ensureLoaded(),
      this.announcementService.getActive(),
    ]);

    if (employees.status === 'fulfilled') {
      this.employeeCount.set(employees.value.length);
      this.activeEmployeeCount.set(employees.value.filter((e) => e.status === 'Active').length);
    }
    if (pendingLeave.status === 'fulfilled') this.pendingLeaveCount.set(pendingLeave.value.length);
    if (pfProfiles.status === 'fulfilled') this.pfEnrolledCount.set(pfProfiles.value.length);
    if (payrollRuns.status === 'fulfilled' && payrollRuns.value.length > 0) {
      const latest = payrollRuns.value[0];
      const monthName = new Date(2000, latest.payPeriodMonth - 1, 1).toLocaleString('default', { month: 'short' });
      this.latestPayrollLabel.set(`${monthName} ${latest.payPeriodYear}`);
      this.latestPayrollStatus.set(latest.status);
    }
    if (subscription.status === 'fulfilled') this.subscription.set(subscription.value);
    if (announcements.status === 'fulfilled') this.announcements.set(announcements.value);
  }

  dismissBanner(): void {
    this.bannerDismissed.set(true);
  }

  tileClasses(module: ModuleDef): string {
    return `flex size-9 shrink-0 items-center justify-center rounded-xl ${this.tintClasses[module.tone]}`;
  }
}
