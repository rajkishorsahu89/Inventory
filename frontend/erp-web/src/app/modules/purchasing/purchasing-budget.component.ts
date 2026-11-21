import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { PurchaseBudgetSummary, PurchasingService } from './purchasing.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-purchasing-budget',
  standalone: true,
  imports: [FormsModule, ButtonComponent, EmptyStateComponent, IconComponent, InputComponent,
    ModalComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-budget.component.html',
})
export class PurchasingBudgetComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  private readonly toast = inject(ToastService);

  year = signal(new Date().getFullYear());
  summary = signal<PurchaseBudgetSummary | null>(null);
  loading = signal(true);

  yearOptions = computed<SelectOption[]>(() => {
    const y = new Date().getFullYear();
    return [y - 1, y, y + 1].map(yr => ({ value: String(yr), label: String(yr) }));
  });

  overBudgetCount = computed(() =>
    (this.summary()?.months ?? []).filter(m => m.actualAmount > m.budgetAmount && m.budgetAmount > 0).length);

  showModal = signal(false);
  saving = signal(false);
  editingMonth = signal<number | null>(null);
  form = { amount: 0, notes: '' };

  readonly Math = Math;
  readonly String = String;
  readonly monthNames = ['', 'January', 'February', 'March', 'April', 'May', 'June',
    'July', 'August', 'September', 'October', 'November', 'December'];

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  private async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.summary.set(await this.service.getBudgetSummary(this.year()));
    } catch { this.summary.set(null); }
    finally { this.loading.set(false); }
  }

  async changeYear(y: string): Promise<void> {
    this.year.set(+y);
    await this.load();
  }

  openEdit(month: number, currentBudget: number): void {
    this.editingMonth.set(month);
    this.form = { amount: currentBudget, notes: '' };
    this.showModal.set(true);
  }

  async save(): Promise<void> {
    const month = this.editingMonth();
    if (month === null) return;
    this.saving.set(true);
    try {
      await this.service.createBudget({ year: this.year(), month, budgetAmount: this.form.amount, notes: this.form.notes.trim() || null });
      await this.load();
      this.showModal.set(false);
      this.toast.success('Budget saved.');
    } catch { this.toast.error('Could not save budget.'); }
    finally { this.saving.set(false); }
  }

  varianceTone(variance: number, budget: number): 'success' | 'warning' | 'danger' | 'neutral' {
    if (budget === 0) return 'neutral';
    if (variance >= 0) return 'success';
    if (variance < -budget * 0.1) return 'danger';
    return 'warning';
  }

  pct(actual: number, budget: number): number {
    return budget > 0 ? Math.round((actual / budget) * 100) : 0;
  }
}
