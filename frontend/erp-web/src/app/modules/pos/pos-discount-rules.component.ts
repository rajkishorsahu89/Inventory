import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PosService, PosDiscountRuleDto, SaveDiscountRuleRequest } from './pos.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { DatePipe } from '@angular/common';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';

@Component({
  selector: 'app-pos-discount-rules',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, ButtonComponent, CardComponent,
    SkeletonComponent, IconComponent, ModalComponent, TableToolbarComponent, SelectComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Discount Rules" subtitle="Category-level discounts applied automatically at checkout.">
        <app-button (click)="openAdd()">
          <app-icon name="plus" [size]="3.5" /> Add Rule
        </app-button>
      </app-page-header>

      <app-card>
        <app-table-toolbar [(searchValue)]="search" searchPlaceholder="Search rules…" [resultCount]="filtered().length" />
        @if (loading()) {
          <div class="p-5"><app-skeleton [rows]="4" /></div>
        } @else if (filtered().length === 0) {
          <div class="flex flex-col items-center justify-center py-16 text-center">
            <app-icon name="percent" [size]="10" class="mb-3 text-fg-muted" />
            <p class="text-[14px] font-medium text-fg">{{ rules().length === 0 ? 'No discount rules yet' : 'No matches' }}</p>
            <p class="mt-1 text-[12px] text-fg-muted">{{ rules().length === 0 ? 'Create category-level discounts to auto-apply at checkout.' : 'Try a different search.' }}</p>
          </div>
        } @else {
          <div class="overflow-x-auto">
            <table class="app-table">
              <thead>
                <tr>
                  <th>Category</th>
                  <th>Discount %</th>
                  <th>Min Cart Value</th>
                  <th>Valid From</th>
                  <th>Valid To</th>
                  <th>Status</th>
                  <th class="text-right">Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (r of filtered(); track r.id) {
                  <tr>
                    <td class="font-medium text-fg">{{ r.category }}</td>
                    <td>{{ r.discountPct }}%</td>
                    <td>{{ r.minCartValue != null ? r.minCartValue : '—' }}</td>
                    <td>{{ r.validFrom ? (r.validFrom | date:'dd MMM yyyy') : '—' }}</td>
                    <td>{{ r.validTo ? (r.validTo | date:'dd MMM yyyy') : '—' }}</td>
                    <td>
                      @if (r.isActive) {
                        <span class="inline-flex items-center rounded px-1.5 py-0.5 text-[10px] font-semibold bg-success/10 text-success">Active</span>
                      } @else {
                        <span class="inline-flex items-center rounded px-1.5 py-0.5 text-[10px] font-semibold bg-fg-muted/10 text-fg-muted">Inactive</span>
                      }
                    </td>
                    <td class="text-right">
                      <div class="flex items-center justify-end gap-1">
                        <app-button variant="ghost" size="sm" (click)="openEdit(r)">
                          <app-icon name="edit" [size]="3.5" />
                        </app-button>
                        <app-button variant="ghost" size="sm" (click)="confirmDelete(r)">
                          <app-icon name="trash-2" [size]="3.5" class="text-danger" />
                        </app-button>
                      </div>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </app-card>
    </div>

    <!-- Add/Edit Modal -->
    @if (modalOpen()) {
      <app-modal [title]="editing() ? 'Edit Discount Rule' : 'Add Discount Rule'" icon="percent" (close)="modalOpen.set(false)" maxWidth="520px">
        <div class="space-y-4">
          <div class="grid grid-cols-2 gap-4">
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Category *</label>
              <app-select [(ngModel)]="form.category" [options]="categoryOptions()" />
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Discount % *</label>
              <input type="number" [(ngModel)]="form.discountPct" min="0" max="100" step="0.5"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
          </div>
          <div class="grid grid-cols-2 gap-4">
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Min Cart Value</label>
              <input type="number" [(ngModel)]="form.minCartValue" min="0" placeholder="No minimum"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
            <div class="flex items-end pb-1">
              <label class="flex cursor-pointer items-center gap-2 text-[13px] text-fg">
                <input type="checkbox" [(ngModel)]="form.isActive" class="h-4 w-4 rounded" />
                Active
              </label>
            </div>
          </div>
          <div class="grid grid-cols-2 gap-4">
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Valid From</label>
              <input type="date" [(ngModel)]="validFromStr"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Valid To</label>
              <input type="date" [(ngModel)]="validToStr"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
          </div>
        </div>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="modalOpen.set(false)">Cancel</app-button>
          <app-button [loading]="saving()" [disabled]="saving() || !form.category.trim()" (click)="save()">
            <app-icon name="check" [size]="3.5" /> {{ editing() ? 'Save Changes' : 'Add Rule' }}
          </app-button>
        </div>
      </app-modal>
    }

    <!-- Delete confirmation -->
    @if (deleteTarget()) {
      <app-modal title="Delete Rule" icon="trash-2" (close)="deleteTarget.set(null)" maxWidth="380px">
        <p class="text-[13px] text-fg-muted">Delete discount rule for <strong class="text-fg">{{ deleteTarget()!.category }}</strong>? This cannot be undone.</p>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="deleteTarget.set(null)">Cancel</app-button>
          <app-button variant="danger" [loading]="deleting()" (click)="doDelete()">Delete</app-button>
        </div>
      </app-modal>
    }
  `,
})
export class PosDiscountRulesComponent implements OnInit {
  private svc = inject(PosService);
  private toast = inject(ToastService);

  rules = signal<PosDiscountRuleDto[]>([]);
  categories = signal<string[]>([]);
  loading = signal(true);
  search = '';

  readonly categoryOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select category' },
    ...this.categories().map(c => ({ value: c, label: c })),
  ]);

  filtered = computed(() => {
    const q = this.search.toLowerCase();
    return this.rules().filter(r => !q || r.category.toLowerCase().includes(q));
  });

  modalOpen = signal(false);
  editing = signal<PosDiscountRuleDto | null>(null);
  form: SaveDiscountRuleRequest = { category: '', discountPct: 0, minCartValue: null, validFrom: null, validTo: null, isActive: true };
  validFromStr = '';
  validToStr = '';
  saving = signal(false);

  deleteTarget = signal<PosDiscountRuleDto | null>(null);
  deleting = signal(false);

  async ngOnInit() {
    try {
      const [rules, products] = await Promise.all([
        this.svc.getDiscountRules(),
        this.svc.getProducts(),
      ]);
      this.rules.set(rules);
      const cats = [...new Set(products.map(p => p.category).filter((c): c is string => !!c))].sort();
      this.categories.set(cats);
    } catch { this.toast.error('Failed to load discount rules.'); }
    finally { this.loading.set(false); }
  }

  openAdd() {
    this.editing.set(null);
    this.form = { category: '', discountPct: 0, minCartValue: null, validFrom: null, validTo: null, isActive: true };
    this.validFromStr = '';
    this.validToStr = '';
    this.modalOpen.set(true);
  }

  openEdit(r: PosDiscountRuleDto) {
    this.editing.set(r);
    this.form = { category: r.category, discountPct: r.discountPct, minCartValue: r.minCartValue, validFrom: r.validFrom, validTo: r.validTo, isActive: r.isActive };
    this.validFromStr = r.validFrom ? r.validFrom.substring(0, 10) : '';
    this.validToStr = r.validTo ? r.validTo.substring(0, 10) : '';
    this.modalOpen.set(true);
  }

  async save() {
    this.saving.set(true);
    try {
      const req: SaveDiscountRuleRequest = {
        ...this.form,
        validFrom: this.validFromStr ? new Date(this.validFromStr).toISOString() : null,
        validTo: this.validToStr ? new Date(this.validToStr).toISOString() : null,
      };
      const e = this.editing();
      if (e) {
        await this.svc.updateDiscountRule(e.id, req);
        this.toast.success('Rule updated.');
      } else {
        await this.svc.createDiscountRule(req);
        this.toast.success('Rule added.');
      }
      this.rules.set(await this.svc.getDiscountRules());
      this.modalOpen.set(false);
    } catch { this.toast.error('Failed to save rule.'); }
    finally { this.saving.set(false); }
  }

  confirmDelete(r: PosDiscountRuleDto) { this.deleteTarget.set(r); }

  async doDelete() {
    const r = this.deleteTarget();
    if (!r) return;
    this.deleting.set(true);
    try {
      await this.svc.deleteDiscountRule(r.id);
      this.toast.success('Rule deleted.');
      this.rules.set(this.rules().filter(x => x.id !== r.id));
      this.deleteTarget.set(null);
    } catch { this.toast.error('Failed to delete rule.'); }
    finally { this.deleting.set(false); }
  }
}
