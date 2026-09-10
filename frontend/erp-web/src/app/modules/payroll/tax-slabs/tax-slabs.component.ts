import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { TaxSlab, TaxSlabRequest, TaxSlabService } from './tax-slab.service';

interface SlabForm {
  minIncome: number;
  maxIncomeInput: string; // empty = open-ended (null)
  ratePercent: number; // user-facing percentage, e.g. 5 for 5%
}

function emptyForm(): SlabForm {
  return { minIncome: 0, maxIncomeInput: '', ratePercent: 0 };
}

function toRequest(form: SlabForm): TaxSlabRequest {
  return {
    minIncome: Number(form.minIncome),
    maxIncome: form.maxIncomeInput === '' ? null : Number(form.maxIncomeInput),
    rate: Number(form.ratePercent) / 100,
  };
}

@Component({
  selector: 'app-tax-slabs',
  standalone: true,
  imports: [DecimalPipe, FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './tax-slabs.component.html',
})
export class TaxSlabsComponent implements OnInit {
  private readonly taxSlabService = inject(TaxSlabService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Payroll' }];

  loading = signal(true);
  slabs = signal<TaxSlab[]>([]);

  addingSlab = signal(false);
  savingNew = signal(false);
  newForm = emptyForm();

  editingId = signal<string | null>(null);
  saving = signal(false);
  editForm = emptyForm();

  deletingId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      await this.refresh();
    } finally {
      this.loading.set(false);
    }
  }

  private async refresh(): Promise<void> {
    this.slabs.set(await this.taxSlabService.getAll());
  }

  async addSlab(): Promise<void> {
    this.savingNew.set(true);
    try {
      await this.taxSlabService.create(toRequest(this.newForm));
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
      await this.taxSlabService.update(slab.id, toRequest(this.editForm));
      await this.refresh();
      this.editingId.set(null);
      this.toast.success('Tax slab updated.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not update this slab.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(slab: TaxSlab): Promise<void> {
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
