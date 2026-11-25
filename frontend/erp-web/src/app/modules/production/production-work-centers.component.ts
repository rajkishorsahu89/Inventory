import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { ProductionService, WorkCenter } from './production.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { BadgeComponent } from '../../shared/components/badge.component';

@Component({
  selector: 'app-production-work-centers',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, ButtonComponent, CardComponent,
    SkeletonComponent, IconComponent, ModalComponent, TableToolbarComponent, BadgeComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Work Centers" subtitle="Machines and workstations used in production operations.">
        <app-button (click)="openAdd()">
          <app-icon name="plus" [size]="3.5" /> Add Work Center
        </app-button>
      </app-page-header>

      <app-card>
        <app-table-toolbar [(searchValue)]="search" searchPlaceholder="Search work centers…" [resultCount]="filtered().length" />
        @if (loading()) {
          <div class="p-5"><app-skeleton [rows]="4" /></div>
        } @else if (filtered().length === 0) {
          <div class="flex flex-col items-center justify-center py-16 text-center">
            <app-icon name="settings" [size]="10" class="mb-3 text-fg-muted" />
            <p class="text-[14px] font-medium text-fg">{{ workCenters().length === 0 ? 'No work centers yet' : 'No matches' }}</p>
            <p class="mt-1 text-[12px] text-fg-muted">{{ workCenters().length === 0 ? 'Add machines and workstations for operation scheduling.' : 'Try a different search.' }}</p>
          </div>
        } @else {
          <div class="overflow-x-auto">
            <table class="app-table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Description</th>
                  <th class="text-right">Capacity</th>
                  <th>Status</th>
                  <th>Created</th>
                  <th class="text-right">Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (wc of filtered(); track wc.id) {
                  <tr>
                    <td class="font-medium text-fg">{{ wc.name }}</td>
                    <td class="text-fg-muted text-[12px] max-w-xs truncate">{{ wc.description || '—' }}</td>
                    <td class="text-right tabular-nums">{{ wc.capacity }}</td>
                    <td>
                      <app-badge [tone]="wc.isActive ? 'success' : 'neutral'">{{ wc.isActive ? 'Active' : 'Inactive' }}</app-badge>
                    </td>
                    <td class="text-fg-muted text-[12px]">{{ wc.createdAt | date:'dd MMM yyyy' }}</td>
                    <td class="text-right">
                      <div class="flex items-center justify-end gap-1">
                        <app-button variant="ghost" size="sm" (click)="openEdit(wc)">
                          <app-icon name="edit" [size]="3.5" />
                        </app-button>
                        <app-button variant="ghost" size="sm" (click)="toggle(wc)" [loading]="actingId() === wc.id">
                          <app-icon [name]="wc.isActive ? 'eye-off' : 'eye'" [size]="3.5" />
                        </app-button>
                        <app-button variant="ghost" size="sm" (click)="confirmDelete(wc)">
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

    @if (modalOpen()) {
      <app-modal [title]="editing() ? 'Edit Work Center' : 'Add Work Center'" icon="settings" (close)="modalOpen.set(false)" maxWidth="480px">
        <div class="space-y-4">
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Name *</label>
            <input type="text" [(ngModel)]="form.name" placeholder="e.g. CNC Machine 1"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Description</label>
            <input type="text" [(ngModel)]="form.description" placeholder="Optional description…"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Capacity (units/hr)</label>
            <input type="number" [(ngModel)]="form.capacity" min="1" step="1"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
          </div>
        </div>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="modalOpen.set(false)">Cancel</app-button>
          <app-button [loading]="saving()" [disabled]="saving() || !form.name.trim()" (click)="save()">
            <app-icon name="check" [size]="3.5" /> {{ editing() ? 'Save Changes' : 'Add Work Center' }}
          </app-button>
        </div>
      </app-modal>
    }

    @if (deleteTarget()) {
      <app-modal title="Delete Work Center" icon="trash-2" (close)="deleteTarget.set(null)" maxWidth="380px">
        <p class="text-[13px] text-fg-muted">Delete <strong class="text-fg">{{ deleteTarget()!.name }}</strong>? This cannot be undone.</p>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="deleteTarget.set(null)">Cancel</app-button>
          <app-button variant="danger" [loading]="deleting()" (click)="doDelete()">Delete</app-button>
        </div>
      </app-modal>
    }
  `,
})
export class ProductionWorkCentersComponent implements OnInit {
  private svc = inject(ProductionService);
  private toast = inject(ToastService);

  workCenters = signal<WorkCenter[]>([]);
  loading = signal(true);
  search = '';
  actingId = signal<string | null>(null);

  filtered = computed(() => {
    const q = this.search.toLowerCase();
    return this.workCenters().filter(w => !q || w.name.toLowerCase().includes(q) || (w.description ?? '').toLowerCase().includes(q));
  });

  modalOpen = signal(false);
  editing = signal<WorkCenter | null>(null);
  form = { name: '', description: '', capacity: 1 };
  saving = signal(false);

  deleteTarget = signal<WorkCenter | null>(null);
  deleting = signal(false);

  async ngOnInit() {
    try { this.workCenters.set(await this.svc.getWorkCenters()); }
    catch { this.toast.error('Failed to load work centers.'); }
    finally { this.loading.set(false); }
  }

  openAdd() {
    this.editing.set(null);
    this.form = { name: '', description: '', capacity: 1 };
    this.modalOpen.set(true);
  }

  openEdit(wc: WorkCenter) {
    this.editing.set(wc);
    this.form = { name: wc.name, description: wc.description ?? '', capacity: wc.capacity };
    this.modalOpen.set(true);
  }

  async save() {
    this.saving.set(true);
    try {
      const req = { name: this.form.name.trim(), description: this.form.description.trim() || null, capacity: this.form.capacity };
      const e = this.editing();
      if (e) {
        await this.svc.updateWorkCenter(e.id, req);
        this.toast.success('Work center updated.');
      } else {
        await this.svc.createWorkCenter(req);
        this.toast.success('Work center added.');
      }
      this.workCenters.set(await this.svc.getWorkCenters());
      this.modalOpen.set(false);
    } catch { this.toast.error('Failed to save work center.'); }
    finally { this.saving.set(false); }
  }

  async toggle(wc: WorkCenter) {
    this.actingId.set(wc.id);
    try {
      await this.svc.toggleWorkCenter(wc.id);
      this.workCenters.set(await this.svc.getWorkCenters());
    } catch { this.toast.error('Failed to update work center.'); }
    finally { this.actingId.set(null); }
  }

  confirmDelete(wc: WorkCenter) { this.deleteTarget.set(wc); }

  async doDelete() {
    const wc = this.deleteTarget();
    if (!wc) return;
    this.deleting.set(true);
    try {
      await this.svc.deleteWorkCenter(wc.id);
      this.toast.success('Work center deleted.');
      this.workCenters.set(this.workCenters().filter(x => x.id !== wc.id));
      this.deleteTarget.set(null);
    } catch { this.toast.error('Failed to delete work center.'); }
    finally { this.deleting.set(false); }
  }
}
