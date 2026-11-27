import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { AudienceSegment, CreateFormRequest, FormField, MarketingService, OptInForm } from './marketing.service';

const FIELD_TYPES = [
  { value: 'text', label: 'Short text' },
  { value: 'email', label: 'Email' },
  { value: 'phone', label: 'Phone number' },
  { value: 'select', label: 'Dropdown' },
  { value: 'checkbox', label: 'Checkbox' },
];

@Component({
  selector: 'app-marketing-forms',
  standalone: true,
  imports: [DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Web Forms" subtitle="Build embeddable opt-in forms that push contacts into your audience segments.">
        <app-button (click)="openCreate()">
          <app-icon name="plus" [size]="3.5" /> New Form
        </app-button>
      </app-page-header>

      @if (loading()) {
        <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (_ of [1,2,3]; track $index) { <app-skeleton height="140px" /> }
        </div>
      } @else if (forms().length === 0) {
        <app-card>
          <div class="p-12">
            <app-empty-state icon="clipboard-list" title="No forms yet"
              description="Create your first opt-in form to capture leads directly from your website or landing pages." />
          </div>
        </app-card>
      } @else {
        <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (f of forms(); track f.id) {
            <app-card>
              <div class="p-5">
                <div class="mb-3 flex items-start justify-between gap-2">
                  <div>
                    <p class="text-[13px] font-semibold text-fg">{{ f.name }}</p>
                    <p class="mt-0.5 text-[11px] text-fg-muted">{{ f.fields.length }} fields · {{ f.submissionsCount }} submissions</p>
                    @if (f.targetSegmentName) {
                      <p class="mt-0.5 text-[11px] text-primary">→ {{ f.targetSegmentName }}</p>
                    }
                  </div>
                  <app-badge [tone]="f.isActive ? 'success' : 'neutral'">{{ f.isActive ? 'Active' : 'Inactive' }}</app-badge>
                </div>
                <div class="flex gap-2">
                  <app-button size="sm" variant="secondary" (click)="openEmbed(f)">Embed</app-button>
                  <app-button size="sm" variant="secondary" (click)="openEdit(f)">Edit</app-button>
                  <button type="button" (click)="confirmDelete.set(f)" class="ml-auto text-fg-muted hover:text-red-500">
                    <app-icon name="trash" [size]="4" />
                  </button>
                </div>
              </div>
            </app-card>
          }
        </div>
      }
    </div>

    <!-- Create / Edit modal -->
    @if (editing()) {
      <app-modal [title]="isNew() ? 'New Form' : 'Edit Form'" (close)="editing.set(null)">
        <div class="max-h-[70vh] space-y-4 overflow-y-auto">
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Form Name *</label>
            <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.name" placeholder="Newsletter sign-up" />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Target Segment</label>
            <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.targetSegmentId">
              <option value="">No segment</option>
              @for (s of segments(); track s.id) {
                <option [value]="s.id">{{ s.name }}</option>
              }
            </select>
          </div>

          <!-- Fields builder -->
          <div>
            <div class="mb-2 flex items-center justify-between">
              <p class="text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Fields</p>
              <app-button size="sm" variant="secondary" (click)="addField()">+ Add field</app-button>
            </div>
            <div class="space-y-2">
              @for (field of form.fields; track field.id; let i = $index) {
                <div class="flex items-center gap-2 rounded-[5px] border border-border bg-surface-hover p-3">
                  <div class="flex-1 space-y-2">
                    <div class="flex gap-2">
                      <input class="flex-1 rounded-[5px] border border-border bg-surface px-2 py-1 text-[12px] text-fg focus:border-primary focus:outline-none"
                        [(ngModel)]="field.label" placeholder="Field label" />
                      <select class="rounded-[5px] border border-border bg-surface px-2 py-1 text-[12px] text-fg focus:border-primary focus:outline-none"
                        [(ngModel)]="field.type">
                        @for (t of fieldTypes; track t.value) {
                          <option [value]="t.value">{{ t.label }}</option>
                        }
                      </select>
                    </div>
                    <label class="flex cursor-pointer items-center gap-2 text-[12px] text-fg-muted">
                      <input type="checkbox" class="h-3.5 w-3.5 accent-primary" [(ngModel)]="field.required" />
                      Required
                    </label>
                  </div>
                  <button type="button" (click)="removeField(i)" class="text-fg-muted hover:text-red-500">
                    <app-icon name="x" [size]="4" />
                  </button>
                </div>
              }
            </div>
          </div>

          <div class="flex justify-end gap-2 pt-2">
            <app-button variant="secondary" (click)="editing.set(null)">Cancel</app-button>
            <app-button [loading]="saving()" (click)="save()">{{ isNew() ? 'Create Form' : 'Save' }}</app-button>
          </div>
        </div>
      </app-modal>
    }

    <!-- Delete confirm modal -->
    @if (confirmDelete()) {
      <app-modal title="Delete Form" (close)="confirmDelete.set(null)">
        <div class="space-y-4">
          <p class="text-[13px] text-fg">Are you sure you want to delete <strong>{{ confirmDelete()!.name }}</strong>? This cannot be undone.</p>
          <div class="flex justify-end gap-2">
            <app-button variant="secondary" (click)="confirmDelete.set(null)">Cancel</app-button>
            <app-button variant="danger" [loading]="deleting()" (click)="del()">Delete</app-button>
          </div>
        </div>
      </app-modal>
    }

    <!-- Embed modal -->
    @if (embedForm()) {
      <app-modal [title]="'Embed — ' + embedForm()!.name" (close)="embedForm.set(null)">
        <div class="space-y-4">
          <p class="text-[12px] text-fg-muted">Copy this HTML snippet and paste it into any webpage to display the opt-in form:</p>
          <div class="relative rounded-[5px] border border-border bg-surface-hover p-3">
            <code class="block break-all font-mono text-[11px] text-fg">{{ embedCode(embedForm()!) }}</code>
            <button type="button" (click)="copyEmbed(embedForm()!)"
              class="absolute right-2 top-2 text-fg-muted hover:text-fg">
              <app-icon name="copy" [size]="3.5" />
            </button>
          </div>
          <div class="flex justify-end">
            <app-button variant="secondary" (click)="embedForm.set(null)">Close</app-button>
          </div>
        </div>
      </app-modal>
    }
  `,
})
export class MarketingFormsComponent implements OnInit {
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  forms = signal<OptInForm[]>([]);
  segments = signal<AudienceSegment[]>([]);
  loading = signal(true);
  saving = signal(false);
  editing = signal<OptInForm | null | 'new'>(null);
  embedForm = signal<OptInForm | null>(null);
  confirmDelete = signal<OptInForm | null>(null);
  deleting = signal(false);
  isNew = signal(false);

  form: CreateFormRequest = { name: '', fields: [], targetSegmentId: null };
  fieldTypes = FIELD_TYPES;

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [forms, segments] = await Promise.all([this.svc.getForms(), this.svc.getSegments()]);
      this.forms.set(forms);
      this.segments.set(segments);
    } catch { this.toast.error('Failed to load forms.'); }
    finally { this.loading.set(false); }
  }

  openCreate() {
    this.form = { name: '', fields: [{ id: crypto.randomUUID(), label: 'Full Name', type: 'text', required: true }, { id: crypto.randomUUID(), label: 'Phone', type: 'phone', required: true }], targetSegmentId: null };
    this.isNew.set(true);
    this.editing.set('new' as any);
  }

  openEdit(f: OptInForm) {
    this.form = { name: f.name, fields: f.fields.map((x) => ({ ...x })), targetSegmentId: f.targetSegmentId };
    this.isNew.set(false);
    this.editing.set(f);
  }

  openEmbed(f: OptInForm) { this.embedForm.set(f); }

  addField() {
    this.form.fields = [...this.form.fields, { id: crypto.randomUUID(), label: '', type: 'text', required: false }];
  }

  removeField(i: number) {
    this.form.fields = this.form.fields.filter((_, idx) => idx !== i);
  }

  async save() {
    if (!this.form.name) { this.toast.error('Form name is required.'); return; }
    this.saving.set(true);
    try {
      if (this.isNew()) {
        const f = await this.svc.createForm(this.form);
        this.forms.update((list) => [...list, f]);
        this.toast.success('Form created.');
      } else {
        const existing = this.editing() as OptInForm;
        await this.svc.updateForm(existing.id, this.form);
        this.forms.set(await this.svc.getForms());
        this.toast.success('Form updated.');
      }
      this.editing.set(null);
    } catch { this.toast.error('Failed to save form.'); }
    finally { this.saving.set(false); }
  }

  async del() {
    const f = this.confirmDelete();
    if (!f) return;
    this.deleting.set(true);
    try {
      await this.svc.deleteForm(f.id);
      this.forms.update((list) => list.filter((x) => x.id !== f.id));
      this.confirmDelete.set(null);
      this.toast.success('Form deleted.');
    } catch { this.toast.error('Failed to delete form.'); }
    finally { this.deleting.set(false); }
  }

  embedCode(f: OptInForm): string {
    return `<iframe src="${location.origin}/forms/${f.embedToken}" width="100%" height="400" frameborder="0" style="border:none;border-radius:8px"></iframe>`;
  }

  async copyEmbed(f: OptInForm) {
    try { await navigator.clipboard.writeText(this.embedCode(f)); this.toast.success('Copied!'); }
    catch { this.toast.error('Copy failed.'); }
  }
}
