import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { ProductionService, MrpSuggestion } from './production.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-production-mrp',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, IconComponent, ModalComponent, BadgeComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Material Requirements Planning" subtitle="Suggested work orders based on inventory levels and active BOMs.">
        <app-button (click)="run()" [loading]="loading()">
          <app-icon name="play-circle" [size]="3.5" /> Run MRP
        </app-button>
      </app-page-header>

      @if (loading()) {
        <div class="p-5"><app-skeleton [rows]="5" /></div>
      } @else if (!hasRun()) {
        <div class="flex flex-col items-center justify-center py-20 text-center">
          <app-icon name="package" [size]="12" class="mb-4 text-fg-muted" />
          <p class="text-[14px] font-medium text-fg">Run MRP to see suggestions</p>
          <p class="mt-1 text-[12px] text-fg-muted">MRP analyses your inventory levels and active BOMs to suggest work orders.</p>
          <app-button class="mt-4" (click)="run()">
            <app-icon name="play-circle" [size]="3.5" /> Run MRP Now
          </app-button>
        </div>
      } @else if (suggestions().length === 0) {
        <div class="flex flex-col items-center justify-center py-20 text-center">
          <app-icon name="check-circle" [size]="12" class="mb-4 text-success" />
          <p class="text-[14px] font-medium text-fg">All products are sufficiently stocked</p>
          <p class="mt-1 text-[12px] text-fg-muted">No work orders are needed at this time.</p>
        </div>
      } @else {
        <div class="mb-2 flex items-center gap-2 text-[12px] text-fg-muted">
          <app-icon name="alert-circle" [size]="3.5" />
          <span>{{ suggestions().length }} product{{ suggestions().length !== 1 ? 's' : '' }} need production. Click "Create WO" to schedule.</span>
        </div>
        <app-card>
          <div class="overflow-x-auto">
            <table class="app-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>BOM</th>
                  <th class="text-right">Current Stock</th>
                  <th class="text-right">Suggested Qty</th>
                  <th>Reason</th>
                  <th class="text-right">Action</th>
                </tr>
              </thead>
              <tbody>
                @for (s of suggestions(); track s.bomId) {
                  <tr>
                    <td class="font-medium text-fg">{{ s.productName }}</td>
                    <td class="text-fg-muted font-mono text-[12px]">{{ s.bomNumber }}</td>
                    <td class="text-right tabular-nums">
                      <app-badge [tone]="stockTone(s.currentStock)">{{ s.currentStock }}</app-badge>
                    </td>
                    <td class="text-right tabular-nums font-semibold text-fg">{{ s.suggestedQty }}</td>
                    <td class="text-[12px] text-fg-muted">{{ s.reason }}</td>
                    <td class="text-right">
                      <app-button size="sm" (click)="openCreateWo(s)" [loading]="creatingId() === s.bomId">
                        <app-icon name="plus" [size]="3.5" /> Create WO
                      </app-button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </app-card>
      }
    </div>

    @if (createModal()) {
      <app-modal title="Create Work Order" icon="settings" (close)="createModal.set(null)" maxWidth="480px">
        @let s = createModal()!;
        <div class="space-y-4">
          <div class="rounded-[5px] bg-surface-hover p-3 text-[12px]">
            <p class="font-semibold text-fg">{{ s.productName }}</p>
            <p class="text-fg-muted">BOM: {{ s.bomNumber }} · Suggested: {{ s.suggestedQty }}</p>
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Qty *</label>
              <input type="number" [(ngModel)]="woForm.qty" min="1"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
            <div></div>
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Start Date *</label>
              <input type="date" [(ngModel)]="woForm.startDate"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">End Date *</label>
              <input type="date" [(ngModel)]="woForm.endDate"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
          </div>
        </div>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="createModal.set(null)">Cancel</app-button>
          <app-button [loading]="saving()" [disabled]="saving() || !woForm.startDate || !woForm.endDate" (click)="createWo(s)">
            <app-icon name="check" [size]="3.5" /> Create Work Order
          </app-button>
        </div>
      </app-modal>
    }
  `,
})
export class ProductionMrpComponent implements OnInit {
  private svc = inject(ProductionService);
  private toast = inject(ToastService);

  suggestions = signal<MrpSuggestion[]>([]);
  loading = signal(false);
  hasRun = signal(false);
  creatingId = signal<string | null>(null);

  createModal = signal<MrpSuggestion | null>(null);
  saving = signal(false);
  woForm = { qty: 1, startDate: '', endDate: '' };

  async ngOnInit() { await this.run(); }

  async run() {
    this.loading.set(true);
    try {
      this.suggestions.set(await this.svc.getMrpSuggestions());
      this.hasRun.set(true);
    } catch { this.toast.error('Failed to run MRP.'); }
    finally { this.loading.set(false); }
  }

  stockTone(stock: number): BadgeTone {
    if (stock <= 0) return 'danger';
    return 'warning';
  }

  openCreateWo(s: MrpSuggestion) {
    const today = new Date().toISOString().substring(0, 10);
    const twoWeeks = new Date(Date.now() + 14 * 86400000).toISOString().substring(0, 10);
    this.woForm = { qty: s.suggestedQty, startDate: today, endDate: twoWeeks };
    this.createModal.set(s);
  }

  async createWo(s: MrpSuggestion) {
    this.saving.set(true);
    try {
      await this.svc.createWorkOrder({
        bomId: s.bomId,
        plannedQty: this.woForm.qty,
        plannedStartDate: this.woForm.startDate,
        plannedEndDate: this.woForm.endDate,
        notes: `MRP suggestion — ${s.reason}`,
        priority: 'High',
      });
      this.toast.success(`Work order created for ${s.productName}.`);
      this.createModal.set(null);
      this.suggestions.set(this.suggestions().filter(x => x.bomId !== s.bomId));
    } catch { this.toast.error('Failed to create work order.'); }
    finally { this.saving.set(false); }
  }
}
