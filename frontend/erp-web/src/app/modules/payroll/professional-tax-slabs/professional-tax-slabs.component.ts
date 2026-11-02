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
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ProfessionalTaxSlab, ProfessionalTaxSlabService } from './professional-tax-slab.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';

const PAGE_SIZE = 20;

const INDIAN_STATES = [
  'Andhra Pradesh', 'Arunachal Pradesh', 'Assam', 'Bihar', 'Chhattisgarh', 'Goa', 'Gujarat', 'Haryana',
  'Himachal Pradesh', 'Jharkhand', 'Karnataka', 'Kerala', 'Madhya Pradesh', 'Maharashtra', 'Manipur',
  'Meghalaya', 'Mizoram', 'Nagaland', 'Odisha', 'Punjab', 'Rajasthan', 'Sikkim', 'Tamil Nadu', 'Telangana',
  'Tripura', 'Uttar Pradesh', 'Uttarakhand', 'West Bengal',
  'Andaman and Nicobar Islands', 'Chandigarh', 'Dadra and Nagar Haveli and Daman and Diu', 'Delhi',
  'Jammu and Kashmir', 'Ladakh', 'Lakshadweep', 'Puducherry',
];

interface SlabForm {
  minIncome: number;
  maxIncomeInput: string; // empty = open-ended (null)
  amount: number;
}

function emptyForm(): SlabForm {
  return { minIncome: 0, maxIncomeInput: '', amount: 0 };
}

@Component({
  selector: 'app-professional-tax-slabs',
  standalone: true,
  imports: [
    FormsModule,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    PaginationComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
  ],
  templateUrl: './professional-tax-slabs.component.html',
})
export class ProfessionalTaxSlabsComponent implements OnInit {
  private readonly service = inject(ProfessionalTaxSlabService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Payroll' }];

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedSlabs = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.slabs().slice(start, start + this.pageSize);
  });

  readonly stateOptions: SelectOption[] = [
    { value: '', label: 'All states' },
    ...INDIAN_STATES.map((s) => ({ value: s, label: s })),
  ];

  // A slab always belongs to one state — this filter is only for the view, so
  // "Add slab" needs its own state picker when nothing's selected here.
  stateFilter = signal('');

  loading = signal(true);
  slabs = signal<ProfessionalTaxSlab[]>([]);

  addingSlab = signal(false);
  savingNew = signal(false);
  newForm = emptyForm();
  newState = '';

  editingId = signal<string | null>(null);
  readonly editingSlab = computed(() => this.slabs().find(s => s.id === this.editingId()) ?? null);
  saving = signal(false);
  editForm = emptyForm();

  deletingId = signal<string | null>(null);
  confirmDeleteSlab = signal<ProfessionalTaxSlab | null>(null);

  distinctStateCount = computed(() => new Set(this.slabs().map((s) => s.state)).size);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      await this.refresh();
    } finally {
      this.loading.set(false);
    }
  }

  async onFilterChange(): Promise<void> {
    this.addingSlab.set(false);
    this.editingId.set(null);
    this.page.set(1);
    this.loading.set(true);
    try {
      await this.refresh();
    } finally {
      this.loading.set(false);
    }
  }

  private async refresh(): Promise<void> {
    this.slabs.set(await this.service.getAll(this.stateFilter() || undefined));
  }

  startAdd(): void {
    this.newForm = emptyForm();
    this.newState = this.stateFilter();
    this.addingSlab.set(true);
  }

  async addSlab(): Promise<void> {
    this.savingNew.set(true);
    try {
      await this.service.create({
        state: this.newState,
        minIncome: Number(this.newForm.minIncome),
        maxIncome: this.newForm.maxIncomeInput === '' ? null : Number(this.newForm.maxIncomeInput),
        amount: Number(this.newForm.amount),
      });
      await this.refresh();
      this.addingSlab.set(false);
      this.toast.success('Professional Tax slab added.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not add this slab.');
    } finally {
      this.savingNew.set(false);
    }
  }

  startEdit(slab: ProfessionalTaxSlab): void {
    this.editingId.set(slab.id);
    this.editForm = {
      minIncome: slab.minIncome,
      maxIncomeInput: slab.maxIncome === null ? '' : String(slab.maxIncome),
      amount: slab.amount,
    };
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  async saveEdit(slab: ProfessionalTaxSlab): Promise<void> {
    this.saving.set(true);
    try {
      await this.service.update(slab.id, {
        minIncome: Number(this.editForm.minIncome),
        maxIncome: this.editForm.maxIncomeInput === '' ? null : Number(this.editForm.maxIncomeInput),
        amount: Number(this.editForm.amount),
      });
      await this.refresh();
      this.editingId.set(null);
      this.toast.success('Professional Tax slab updated.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not update this slab.');
    } finally {
      this.saving.set(false);
    }
  }

  askDelete(slab: ProfessionalTaxSlab): void {
    this.confirmDeleteSlab.set(slab);
  }

  cancelDelete(): void {
    this.confirmDeleteSlab.set(null);
  }

  async remove(slab: ProfessionalTaxSlab): Promise<void> {
    this.confirmDeleteSlab.set(null);
    this.deletingId.set(slab.id);
    try {
      await this.service.delete(slab.id);
      this.slabs.update((list) => list.filter((s) => s.id !== slab.id));
      this.toast.success('Professional Tax slab deleted.');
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
