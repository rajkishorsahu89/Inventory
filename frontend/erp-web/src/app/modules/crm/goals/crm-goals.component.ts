import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService } from '../../../core/auth/auth.service';
import { OrgUser, UsersService } from '../../team/users.service';
import { Opportunity, OpportunityService } from '../opportunities/opportunity.service';
import { SalesGoal, SalesGoalService } from './sales-goal.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';

function currentMonthKey(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
}

function currentQuarterKey(): string {
  const d = new Date();
  const q = Math.ceil((d.getMonth() + 1) / 3);
  return `${d.getFullYear()}-Q${q}`;
}

function oppInPeriod(opp: Opportunity, periodKey: string, period: string): boolean {
  if (!opp.expectedCloseDate) return false;
  const d = new Date(opp.expectedCloseDate);
  if (period === 'Monthly') {
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}` === periodKey;
  }
  // Quarterly: "2026-Q4"
  const [year, qPart] = periodKey.split('-');
  const q = parseInt(qPart.slice(1));
  return d.getFullYear() === parseInt(year) && Math.ceil((d.getMonth() + 1) / 3) === q;
}

@Component({
  selector: 'app-crm-goals',
  standalone: true,
  imports: [
    CurrencyPipe, FormsModule,
    ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent,
    OrgCurrencyPipe],
  templateUrl: './crm-goals.component.html',
})
export class CrmGoalsComponent implements OnInit {
  private readonly goalService = inject(SalesGoalService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly opportunityService = inject(OpportunityService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthService);

  loading = signal(true);
  goals = signal<SalesGoal[]>([]);
  opportunities = signal<Opportunity[]>([]);
  users = signal<OrgUser[]>([]);
  showModal = signal(false);
  editingGoal = signal<SalesGoal | null>(null);
  showConfirmDelete = signal(false);
  pendingDeleteId = signal<string | null>(null);
  saving = signal(false);
  deletingId = signal<string | null>(null);

  form = {
    userId: null as string | null,
    period: 'Monthly',
    periodKey: currentMonthKey(),
    targetAmount: 0,
  };
  formError = signal('');

  readonly wonOpportunities = computed(() => this.opportunities().filter(o => o.stage === 'ClosedWon'));

  readonly goalsWithAttainment = computed(() =>
    this.goals().map(goal => {
      const wonInPeriod = this.wonOpportunities().filter(o =>
        oppInPeriod(o, goal.periodKey, goal.period) &&
        (!goal.userId || o.ownerId === goal.userId)
      );
      const achieved = wonInPeriod.reduce((s, o) => s + o.estimatedValue, 0);
      const pct = goal.targetAmount > 0 ? Math.min(100, Math.round((achieved / goal.targetAmount) * 100)) : 0;
      const ownerName = goal.userId
        ? (this.users().find(u => u.id === goal.userId) ?? null)
        : null;
      return { ...goal, achieved, pct, ownerName };
    })
  );

  readonly teamGoal = computed(() => {
    const key = currentMonthKey();
    return this.goalsWithAttainment().find(g => !g.userId && g.periodKey === key) ?? null;
  });

  async ngOnInit(): Promise<void> {
    try {
      const [goals, opps, users] = await Promise.all([
        this.goalService.getAll(),
        this.opportunityService.getAll(),
        this.usersService.getAll().catch(() => [] as OrgUser[]),
      ]);
      this.goals.set(goals);
      this.opportunities.set(opps);
      this.users.set(users);
    } finally {
      this.loading.set(false);
    }
  }

  openModal(): void {
    this.editingGoal.set(null);
    this.form = { userId: null, period: 'Monthly', periodKey: currentMonthKey(), targetAmount: 0 };
    this.formError.set('');
    this.showModal.set(true);
  }

  openEdit(goal: SalesGoal): void {
    this.editingGoal.set(goal);
    this.form = { userId: goal.userId, period: goal.period, periodKey: goal.periodKey, targetAmount: goal.targetAmount };
    this.formError.set('');
    this.showModal.set(true);
  }

  onPeriodChange(): void {
    this.form.periodKey = this.form.period === 'Monthly' ? currentMonthKey() : currentQuarterKey();
  }

  async save(): Promise<void> {
    if (this.form.targetAmount <= 0) { this.formError.set('Target amount must be positive.'); return; }
    this.saving.set(true);
    const editing = this.editingGoal();
    try {
      if (editing) {
        await this.goalService.update(editing.id, this.form.targetAmount);
        this.toast.success('Goal updated.');
      } else {
        await this.goalService.create(this.form);
        this.toast.success('Goal created.');
      }
      this.showModal.set(false);
      this.goals.set(await this.goalService.getAll());
    } catch {
      this.formError.set('Could not save the goal — please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  confirmDelete(id: string): void {
    this.pendingDeleteId.set(id);
    this.showConfirmDelete.set(true);
  }

  cancelDelete(): void {
    this.pendingDeleteId.set(null);
    this.showConfirmDelete.set(false);
  }

  async deleteGoal(): Promise<void> {
    const id = this.pendingDeleteId();
    if (!id) return;
    this.deletingId.set(id);
    this.showConfirmDelete.set(false);
    try {
      await this.goalService.delete(id);
      this.goals.update(list => list.filter(g => g.id !== id));
      this.toast.success('Goal removed.');
    } catch {
      this.toast.error('Could not delete the goal.');
    } finally {
      this.deletingId.set(null);
      this.pendingDeleteId.set(null);
    }
  }

  userName(userId: string | null): string {
    if (!userId) return 'Team';
    const u = this.users().find(u => u.id === userId);
    return u ? `${u.firstName} ${u.lastName}` : 'Unknown';
  }

  attainmentBarClass(pct: number): string {
    if (pct >= 100) return 'bg-emerald-500';
    if (pct >= 75) return 'bg-primary';
    if (pct >= 40) return 'bg-amber-500';
    return 'bg-red-400';
  }
}
