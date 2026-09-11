import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { EntitledModulesStore } from '../../core/modules/entitled-modules.store';
import { MODULE_TONE_CLASSES, ModuleDef } from '../../core/modules/module-registry';
import { Subscription, SubscriptionService } from '../../core/organisation/subscription.service';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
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

const MS_PER_DAY = 24 * 60 * 60 * 1000;

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [RouterLink, IconComponent, StatCardComponent],
  templateUrl: './dashboard.component.html',
})
export class DashboardComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly entitledModules = inject(EntitledModulesStore);
  private readonly employeeService = inject(EmployeeService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly pfProfileService = inject(PfProfileService);
  private readonly subscriptionService = inject(SubscriptionService);

  readonly comingSoonModules = COMING_SOON_MODULES;
  readonly toneClasses = MODULE_TONE_CLASSES;
  loading = signal(true);

  employeeCount = signal<number | null>(null);
  pendingLeaveCount = signal<number | null>(null);
  latestPayrollLabel = signal('No runs yet');
  pfEnrolledCount = signal<number | null>(null);

  subscription = signal<Subscription | null>(null);
  bannerDismissed = signal(false);

  trialDaysRemaining = computed(() => {
    const sub = this.subscription();
    if (!sub?.trialEndsAt) return 0;
    return Math.max(0, Math.ceil((new Date(sub.trialEndsAt).getTime() - Date.now()) / MS_PER_DAY));
  });

  async ngOnInit(): Promise<void> {
    const [employees, pendingLeave, payrollRuns, pfProfiles, subscription] = await Promise.allSettled([
      this.employeeService.getAll(),
      this.leaveAdminService.getPending(),
      this.payrollRunService.getAll(),
      this.pfProfileService.getAll(),
      this.subscriptionService.getSubscription(),
      this.entitledModules.ensureLoaded(),
    ]);

    if (employees.status === 'fulfilled') this.employeeCount.set(employees.value.length);
    if (pendingLeave.status === 'fulfilled') this.pendingLeaveCount.set(pendingLeave.value.length);
    if (pfProfiles.status === 'fulfilled') this.pfEnrolledCount.set(pfProfiles.value.length);
    if (payrollRuns.status === 'fulfilled' && payrollRuns.value.length > 0) {
      const latest = payrollRuns.value[0];
      this.latestPayrollLabel.set(`${latest.status} · ${latest.payPeriodMonth}/${latest.payPeriodYear}`);
    }
    if (subscription.status === 'fulfilled') this.subscription.set(subscription.value);

    this.loading.set(false);
  }

  dismissBanner(): void {
    this.bannerDismissed.set(true);
  }

  tileClasses(module: ModuleDef): string {
    return `flex size-14 items-center justify-center rounded-2xl text-white shadow-[var(--shadow-button)] transition-transform duration-200 group-hover:-translate-y-0.5 group-hover:scale-105 ${this.toneClasses[module.tone]}`;
  }
}
