import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ContractsService, ContractClause, SaveClauseRequest } from './contracts.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';

@Component({
  selector: 'app-contract-clauses',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, ButtonComponent, CardComponent,
    SkeletonComponent, IconComponent, ModalComponent, TableToolbarComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Clause Library" subtitle="Reusable contract clauses you can insert into any contract.">
        <app-button (click)="openAdd()">
          <app-icon name="plus" [size]="3.5" /> Add Clause
        </app-button>
      </app-page-header>

      <app-card>
        <app-table-toolbar [(searchValue)]="search" searchPlaceholder="Search clauses…" [resultCount]="filtered().length" />
        @if (loading()) {
          <div class="p-5"><app-skeleton [rows]="4" /></div>
        } @else if (filtered().length === 0) {
          <div class="flex flex-col items-center justify-center py-16 text-center">
            <app-icon name="book-open" [size]="10" class="mb-3 text-fg-muted" />
            <p class="text-[14px] font-medium text-fg">{{ clauses().length === 0 ? 'No clauses yet' : 'No matches' }}</p>
            <p class="mt-1 text-[12px] text-fg-muted">{{ clauses().length === 0 ? 'Add reusable clauses to speed up contract drafting.' : 'Try a different search.' }}</p>
          </div>
        } @else {
          <div class="overflow-x-auto">
            <table class="app-table">
              <thead>
                <tr>
                  <th>Title</th>
                  <th>Category</th>
                  <th>Content</th>
                  <th class="text-right">Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (c of filtered(); track c.id) {
                  <tr>
                    <td class="font-medium text-fg">{{ c.title }}</td>
                    <td>
                      <span class="inline-flex items-center rounded px-1.5 py-0.5 text-[10px] font-semibold bg-primary/10 text-primary">{{ c.category }}</span>
                    </td>
                    <td class="max-w-xs truncate text-fg-muted text-[12px]">{{ stripHtml(c.content) }}</td>
                    <td class="text-right">
                      <div class="flex items-center justify-end gap-1">
                        <app-button variant="ghost" size="sm" (click)="openEdit(c)">
                          <app-icon name="edit" [size]="3.5" />
                        </app-button>
                        <app-button variant="ghost" size="sm" (click)="confirmDelete(c)">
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
      <app-modal [title]="editing() ? 'Edit Clause' : 'Add Clause'" icon="file-text" (close)="modalOpen.set(false)" maxWidth="560px">
        <div class="space-y-4">
          <div class="grid grid-cols-2 gap-4">
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Title *</label>
              <input type="text" [(ngModel)]="form.title" placeholder="e.g. Confidentiality Clause"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Category</label>
              <input type="text" [(ngModel)]="form.category" placeholder="e.g. Confidentiality, Liability…"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Clause Text *</label>
            <textarea [(ngModel)]="form.content" rows="8" placeholder="Enter the full clause text. HTML formatting is supported."
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10 resize-y font-mono text-[12px]"></textarea>
            <p class="mt-1 text-[11px] text-fg-muted">HTML formatting supported: &lt;p&gt;, &lt;b&gt;, &lt;ul&gt;, &lt;ol&gt;, etc.</p>
          </div>
        </div>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="modalOpen.set(false)">Cancel</app-button>
          <app-button [loading]="saving()" [disabled]="saving() || !form.title.trim() || !form.content.trim()" (click)="save()">
            <app-icon name="check" [size]="3.5" /> {{ editing() ? 'Save Changes' : 'Add Clause' }}
          </app-button>
        </div>
      </app-modal>
    }

    <!-- Delete confirmation -->
    @if (deleteTarget()) {
      <app-modal title="Delete Clause" icon="trash-2" (close)="deleteTarget.set(null)" maxWidth="380px">
        <p class="text-[13px] text-fg-muted">Delete <strong class="text-fg">{{ deleteTarget()!.title }}</strong>? This cannot be undone.</p>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="deleteTarget.set(null)">Cancel</app-button>
          <app-button variant="danger" [loading]="deleting()" (click)="doDelete()">Delete</app-button>
        </div>
      </app-modal>
    }
  `,
})
export class ContractClausesComponent implements OnInit {
  private svc = inject(ContractsService);
  private toast = inject(ToastService);

  clauses = signal<ContractClause[]>([]);
  loading = signal(true);
  search = '';

  filtered = computed(() => {
    const q = this.search.toLowerCase();
    return this.clauses().filter(c =>
      !q || c.title.toLowerCase().includes(q) || c.category.toLowerCase().includes(q) || c.content.toLowerCase().includes(q)
    );
  });

  modalOpen = signal(false);
  editing = signal<ContractClause | null>(null);
  form: SaveClauseRequest = { title: '', content: '', category: 'General' };
  saving = signal(false);

  deleteTarget = signal<ContractClause | null>(null);
  deleting = signal(false);

  async ngOnInit() {
    try { this.clauses.set(await this.svc.getClauses()); }
    catch { this.toast.error('Failed to load clauses.'); }
    finally { this.loading.set(false); }
  }

  openAdd() {
    this.editing.set(null);
    this.form = { title: '', content: '', category: 'General' };
    this.modalOpen.set(true);
  }

  openEdit(c: ContractClause) {
    this.editing.set(c);
    this.form = { title: c.title, content: c.content, category: c.category };
    this.modalOpen.set(true);
  }

  async save() {
    this.saving.set(true);
    try {
      const e = this.editing();
      if (e) {
        await this.svc.updateClause(e.id, this.form);
        this.toast.success('Clause updated.');
      } else {
        await this.svc.createClause(this.form);
        this.toast.success('Clause added.');
      }
      this.clauses.set(await this.svc.getClauses());
      this.modalOpen.set(false);
    } catch { this.toast.error('Failed to save clause.'); }
    finally { this.saving.set(false); }
  }

  confirmDelete(c: ContractClause) { this.deleteTarget.set(c); }

  async doDelete() {
    const c = this.deleteTarget();
    if (!c) return;
    this.deleting.set(true);
    try {
      await this.svc.deleteClause(c.id);
      this.toast.success('Clause deleted.');
      this.clauses.set(this.clauses().filter(x => x.id !== c.id));
      this.deleteTarget.set(null);
    } catch { this.toast.error('Failed to delete clause.'); }
    finally { this.deleting.set(false); }
  }

  stripHtml(html: string): string {
    return html.replace(/<[^>]*>/g, ' ').replace(/\s+/g, ' ').trim();
  }
}
