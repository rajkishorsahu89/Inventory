import { CurrencyPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { InsurancePlan, InsurancePlanRequest, InsurancePlanService, InsurancePlanType } from './insurance-plan.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';

const PAGE_SIZE = 20;

const TYPE_OPTIONS: SelectOption[] = [
  { value: 'Health', label: 'Health' },
  { value: 'Life', label: 'Life' },
  { value: 'Accident', label: 'Accident' },
];

const TYPE_TONES: Record<string, BadgeTone> = {
  Health: 'primary',
  Life: 'success',
  Accident: 'warning',
};

@Component({
  selector: 'app-insurance-plans',
  standalone: true,
  imports: [
    CurrencyPipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, PaginationComponent, SelectComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe],
  templateUrl: './insurance-plans.component.html',
})
export class InsurancePlansComponent implements OnInit {
  private readonly planService = inject(InsurancePlanService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly typeOptions = TYPE_OPTIONS;

  plans = signal<InsurancePlan[]>([]);
  loading = signal(true);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedPlans = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.plans().slice(start, start + this.pageSize);
  });

  activePlanCount = computed(() => this.plans().filter((p) => p.isActive).length);
  totalActivePremium = computed(() => this.plans().filter((p) => p.isActive).reduce((s, p) => s + p.monthlyPremium, 0));

  editingId = signal<string | null>(null);
  readonly editingPlan = computed(() => this.plans().find(p => p.id === this.editingId()) ?? null);
  editingForm = { name: '', provider: '', type: 'Health', coverageAmount: 0, monthlyPremium: 0 };
  saving = signal(false);
  togglingId = signal<string | null>(null);

  // Add modal
  addingPlan = signal(false);
  addForm: InsurancePlanRequest = { name: '', provider: '', type: 'Health', coverageAmount: 0, monthlyPremium: 0 };
  addSaving = signal(false);
  addError = signal('');

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.plans.set(await this.planService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startAdd(): void {
    this.addForm = { name: '', provider: '', type: 'Health', coverageAmount: 0, monthlyPremium: 0 };
    this.addError.set('');
    this.addingPlan.set(true);
  }

  cancelAdd(): void {
    this.addingPlan.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addForm.name.trim() || !this.addForm.provider.trim()) {
      this.addError.set('Plan name and provider are required.');
      return;
    }
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.planService.create({
        name: this.addForm.name.trim(),
        provider: this.addForm.provider.trim(),
        type: this.addForm.type as InsurancePlanType,
        coverageAmount: Number(this.addForm.coverageAmount),
        monthlyPremium: Number(this.addForm.monthlyPremium),
      });
      this.toast.success('Insurance plan created.');
      this.addingPlan.set(false);
      await this.refresh();
    } catch (err) {
      this.addError.set(this.extractErrorMessage(err) ?? 'Could not create this plan — the name may already be in use.');
    } finally {
      this.addSaving.set(false);
    }
  }

  startEdit(plan: InsurancePlan): void {
    this.editingId.set(plan.id);
    this.editingForm = {
      name: plan.name,
      provider: plan.provider,
      type: plan.type,
      coverageAmount: plan.coverageAmount,
      monthlyPremium: plan.monthlyPremium,
    };
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  async saveEdit(plan: InsurancePlan): Promise<void> {
    if (!this.editingForm.name.trim() || !this.editingForm.provider.trim()) return;

    this.saving.set(true);
    try {
      const request = {
        name: this.editingForm.name.trim(),
        provider: this.editingForm.provider.trim(),
        type: this.editingForm.type as InsurancePlanType,
        coverageAmount: Number(this.editingForm.coverageAmount),
        monthlyPremium: Number(this.editingForm.monthlyPremium),
      };
      await this.planService.update(plan.id, request);
      this.plans.update((list) => list.map((p) => (p.id === plan.id ? { ...p, ...request } : p)));
      this.editingId.set(null);
      this.toast.success('Plan updated.');
    } catch {
      this.toast.error('Could not update this plan — the name may already be in use.');
    } finally {
      this.saving.set(false);
    }
  }

  async toggleActive(plan: InsurancePlan): Promise<void> {
    this.togglingId.set(plan.id);
    try {
      if (plan.isActive) {
        await this.planService.deactivate(plan.id);
        this.toast.info(`${plan.name} is no longer accepting enrollments.`);
      } else {
        await this.planService.activate(plan.id);
        this.toast.success(`${plan.name} is active again.`);
      }
      this.plans.update((list) => list.map((p) => (p.id === plan.id ? { ...p, isActive: !p.isActive } : p)));
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not update this plan.');
    } finally {
      this.togglingId.set(null);
    }
  }

  typeTone(type: string): BadgeTone {
    return TYPE_TONES[type] ?? 'neutral';
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
