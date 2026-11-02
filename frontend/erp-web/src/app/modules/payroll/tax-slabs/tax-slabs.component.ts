import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import {
  TaxRegime,
  TaxSlab,
  TaxSlabService,
  currentFinancialYearStartYear,
  financialYearDisplay,
} from './tax-slab.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';

const PAGE_SIZE = 20;

interface SlabForm {
  minIncome: number;
  maxIncomeInput: string; // empty = open-ended (null)
  ratePercent: number; // user-facing percentage, e.g. 5 for 5%
}

function emptyForm(): SlabForm {
  return { minIncome: 0, maxIncomeInput: '', ratePercent: 0 };
}

@Component({
  selector: 'app-tax-slabs',
  standalone: true,
  imports: [
    DecimalPipe, FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './tax-slabs.component.html',
})
export class TaxSlabsComponent implements OnInit {
  private readonly taxSlabService = inject(TaxSlabService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Payroll' }];

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedSlabs = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.slabs().slice(start, start + this.pageSize);
  });

  private readonly currentFy = currentFinancialYearStartYear();
  readonly financialYearOptions = [this.currentFy - 1, this.currentFy, this.currentFy + 1].map((year) => ({
    value: year,
    label: `FY ${financialYearDisplay(year)}`,
  }));

  financialYearStartYear = signal(this.currentFy);
  regime = signal<TaxRegime>('Old');

  loading = signal(true);
  slabs = signal<TaxSlab[]>([]);

  addingSlab = signal(false);
  savingNew = signal(false);
  newForm = emptyForm();

  editingId = signal<string | null>(null);
  readonly editingSlab = computed(() => this.slabs().find(s => s.id === this.editingId()) ?? null);
  saving = signal(false);
  editForm = emptyForm();

  deletingId = signal<string | null>(null);
  confirmDeleteSlab = signal<TaxSlab | null>(null);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      await this.refresh();
    } finally {
      this.loading.set(false);
    }
  }

  async onScopeChange(): Promise<void> {
    this.addingSlab.set(false);
    this.editingId.set(null);
    this.loading.set(true);
    try {
      await this.refresh();
    } finally {
      this.loading.set(false);
    }
  }

  private async refresh(): Promise<void> {
    this.slabs.set(await this.taxSlabService.getAll(this.financialYearStartYear(), this.regime()));
  }

  async addSlab(): Promise<void> {
    this.savingNew.set(true);
    try {
      await this.taxSlabService.create({
        financialYearStartYear: this.financialYearStartYear(),
        regime: this.regime(),
        minIncome: Number(this.newForm.minIncome),
        maxIncome: this.newForm.maxIncomeInput === '' ? null : Number(this.newForm.maxIncomeInput),
        rate: Number(this.newForm.ratePercent) / 100,
      });
      await this.refresh();
      this.newForm = emptyForm();
      this.addingSlab.set(false);
      this.toast.success('Tax slab added.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not add this slab.');
    } finally {
      this.savingNew.set(false);
    }
  }

  startEdit(slab: TaxSlab): void {
    this.editingId.set(slab.id);
    this.editForm = {
      minIncome: slab.minIncome,
      maxIncomeInput: slab.maxIncome === null ? '' : String(slab.maxIncome),
      ratePercent: slab.rate * 100,
    };
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  async saveEdit(slab: TaxSlab): Promise<void> {
    this.saving.set(true);
    try {
      await this.taxSlabService.update(slab.id, {
        minIncome: Number(this.editForm.minIncome),
        maxIncome: this.editForm.maxIncomeInput === '' ? null : Number(this.editForm.maxIncomeInput),
        rate: Number(this.editForm.ratePercent) / 100,
      });
      await this.refresh();
      this.editingId.set(null);
      this.toast.success('Tax slab updated.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not update this slab.');
    } finally {
      this.saving.set(false);
    }
  }

  askDelete(slab: TaxSlab): void {
    this.confirmDeleteSlab.set(slab);
  }

  cancelDelete(): void {
    this.confirmDeleteSlab.set(null);
  }

  async remove(slab: TaxSlab): Promise<void> {
    this.confirmDeleteSlab.set(null);
    this.deletingId.set(slab.id);
    try {
      await this.taxSlabService.delete(slab.id);
      this.slabs.update((list) => list.filter((s) => s.id !== slab.id));
      this.toast.success('Tax slab deleted.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not delete this slab.');
    } finally {
      this.deletingId.set(null);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
