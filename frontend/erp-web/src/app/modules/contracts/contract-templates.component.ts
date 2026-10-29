import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ContractsService, ContractTemplate, ContractTemplateLine, CreateContractTemplateRequest } from './contracts.service';
import { IconName } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';

interface LineForm { description: string; qty: number; unitPrice: number; }

function blankForm(): CreateContractTemplateRequest & { lines: LineForm[] } {
  return {
    name: '', description: null, contractType: 'Service',
    defaultNotes: null, renewalAlertDays: 30, defaultValue: 0, lines: []
  };
}

interface StarterTemplate {
  icon: IconName; label: string; contractType: string; description: string;
  notes: string; lines: LineForm[];
}

const STARTERS: StarterTemplate[] = [
  {
    icon: 'wallet', label: 'Sales Agreement', contractType: 'Sales',
    description: 'Standard sales contract for product or service delivery',
    notes: 'This agreement outlines the terms and conditions of sale between both parties. Payment is due within 30 days of invoice. Title and risk of loss pass to buyer upon delivery.',
    lines: [
      { description: 'Product / Service Delivery', qty: 1, unitPrice: 0 },
      { description: 'Installation & Setup', qty: 1, unitPrice: 0 },
    ],
  },
  {
    icon: 'briefcase', label: 'Service Agreement', contractType: 'Service',
    description: 'Ongoing service delivery with SLA terms',
    notes: 'The service provider agrees to deliver services as described. Response time SLA: Critical issues within 4 hours, standard issues within 2 business days. Either party may terminate with 30 days written notice.',
    lines: [
      { description: 'Monthly Retainer', qty: 1, unitPrice: 0 },
      { description: 'Support & Maintenance', qty: 1, unitPrice: 0 },
    ],
  },
  {
    icon: 'package', label: 'Purchase Order', contractType: 'Purchase',
    description: 'Purchase agreement for goods or raw materials',
    notes: 'Supplier agrees to deliver goods as per specifications. Delivery timeline as agreed. Buyer reserves the right to inspect goods on delivery and reject non-conforming items within 7 days.',
    lines: [
      { description: 'Goods / Raw Materials', qty: 1, unitPrice: 0 },
      { description: 'Freight & Handling', qty: 1, unitPrice: 0 },
    ],
  },
  {
    icon: 'shield', label: 'NDA', contractType: 'NDA',
    description: 'Mutual non-disclosure and confidentiality agreement',
    notes: 'Both parties agree to keep confidential all proprietary information disclosed during the course of engagement. This obligation survives termination for a period of 3 years. Confidential information excludes data that is publicly known, independently developed, or lawfully obtained from a third party.',
    lines: [],
  },
  {
    icon: 'users', label: 'Employment Contract', contractType: 'Other',
    description: 'Employment terms and conditions agreement',
    notes: 'This contract governs the employment relationship. The employee agrees to adhere to company policies. Notice period: 30 days on either side. The employer may terminate for cause without notice.',
    lines: [
      { description: 'Monthly Salary', qty: 1, unitPrice: 0 },
    ],
  },
];

@Component({
  selector: 'app-contract-templates',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule,
    PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent,
    EmptyStateComponent, IconComponent, InputComponent, ModalComponent,
    BadgeComponent, TableToolbarComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Contract Templates" subtitle="Reusable templates to speed up contract creation">
        <app-button variant="secondary" routerLink="/contracts/list">
          <app-icon name="arrow-left" [size]="3.5" /> Back to Contracts
        </app-button>
        <app-button (click)="openNew()">
          <app-icon name="plus" [size]="3.5" /> New Template
        </app-button>
      </app-page-header>

      <!-- Quick Start starters -->
      <div>
        <p class="mb-3 text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Quick Start — Pre-built Templates</p>
        <div class="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
          @for (s of starters; track s.label) {
            <button type="button" (click)="useStarter(s)"
              class="group flex flex-col items-start gap-2 rounded-[5px] border border-border bg-surface px-4 py-3.5 text-left select-none hover:border-primary hover:bg-primary-bg transition-colors">
              <span class="flex size-8 items-center justify-center rounded-[5px] bg-primary-bg text-primary group-hover:bg-primary group-hover:text-white transition-colors">
                <app-icon [name]="s.icon" [size]="4" />
              </span>
              <div>
                <p class="text-[13px] font-semibold text-fg">{{ s.label }}</p>
                <p class="mt-0.5 text-[11px] text-fg-muted leading-snug">{{ s.description }}</p>
              </div>
            </button>
          }
        </div>
      </div>

      <app-table-toolbar
        searchPlaceholder="Search templates…"
        [searchValue]="search()"
        (searchValueChange)="search.set($event)"
        [resultCount]="filtered().length">
      </app-table-toolbar>

      <app-card>
        @if (loading()) {
          <app-skeleton [rows]="4" />
        } @else if (filtered().length === 0) {
          <app-empty-state icon="file-text"
            title="No templates yet"
            description="Create a template to pre-fill contract type, notes, and line items when creating new contracts.">
            <app-button (click)="openNew()">New Template</app-button>
          </app-empty-state>
        } @else {
          <div class="overflow-x-auto">
            <table class="app-table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Type</th>
                  <th class="text-right">Default Value</th>
                  <th class="text-right">Lines</th>
                  <th>Renewal Alert</th>
                  <th>Created</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (t of filtered(); track t.id) {
                  <tr>
                    <td>
                      <div class="flex items-center gap-2.5">
                        <span class="flex size-7 shrink-0 items-center justify-center rounded-[5px] bg-primary-bg text-primary">
                          <app-icon name="file-text" [size]="3.5" />
                        </span>
                        <div>
                          <div class="font-medium text-fg">{{ t.name }}</div>
                          @if (t.description) {
                            <div class="text-[11px] text-fg-muted">{{ t.description }}</div>
                          }
                        </div>
                      </div>
                    </td>
                    <td>
                      <app-badge [tone]="typeTone(t.contractType)">{{ t.contractType }}</app-badge>
                    </td>
                    <td class="text-right tabular-nums">{{ t.defaultValue | number:'1.2-2' }}</td>
                    <td class="text-right">{{ t.lines.length }}</td>
                    <td>{{ t.renewalAlertDays }} days</td>
                    <td class="text-fg-muted">{{ t.createdAt | date:'mediumDate' }}</td>
                    <td class="text-right">
                      <div class="flex items-center justify-end gap-1">
                        <button type="button" (click)="openEdit(t)"
                          class="rounded-[5px] p-1.5 text-fg-muted hover:bg-surface-hover hover:text-fg" aria-label="Edit">
                          <app-icon name="pencil" [size]="4" />
                        </button>
                        <button type="button" (click)="duplicate(t)"
                          class="rounded-[5px] p-1.5 text-fg-muted hover:bg-surface-hover hover:text-fg" aria-label="Duplicate">
                          <app-icon name="clipboard-list" [size]="4" />
                        </button>
                        <button type="button" (click)="confirmDelete(t.id)"
                          class="rounded-[5px] p-1.5 text-fg-muted hover:bg-danger-bg hover:text-danger" aria-label="Delete">
                          <app-icon name="trash" [size]="4" />
                        </button>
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

    <!-- Create / Edit modal -->
    @if (showModal) {
      <app-modal [title]="editId ? 'Edit Template' : 'New Template'" icon="file-text"
        (close)="showModal = false" maxWidth="560px">
        <div class="grid gap-4">
          <app-input label="Template name" [(ngModel)]="form.name" placeholder="e.g. Standard SaaS Agreement" />

          <div class="grid grid-cols-2 gap-3">
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">Contract Type</label>
              <div class="relative">
                <select [(ngModel)]="form.contractType"
                  class="w-full appearance-none rounded-[5px] border border-border bg-surface-hover py-1.5 pl-3 pr-9 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10">
                  <option>Sales</option><option>Purchase</option><option>Service</option><option>NDA</option><option>Other</option>
                </select>
                <app-icon name="chevron-down" [size]="3.5" class="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-fg-subtle" />
              </div>
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">Renewal Alert (days)</label>
              <input type="number" [(ngModel)]="form.renewalAlertDays"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
          </div>

          <div>
            <label class="mb-1 block text-[11px] font-medium text-fg">Description <span class="text-fg-subtle">(optional)</span></label>
            <input type="text" [(ngModel)]="form.description"
              placeholder="Short description shown to users when picking a template"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
          </div>

          <div>
            <label class="mb-1 block text-[11px] font-medium text-fg">Default Notes <span class="text-fg-subtle">(optional)</span></label>
            <textarea [(ngModel)]="form.defaultNotes" rows="2"
              placeholder="Pre-filled notes / terms for contracts using this template"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10 resize-none"></textarea>
          </div>

          <!-- Line items -->
          <div>
            <div class="mb-2 flex items-center justify-between">
              <label class="text-[11px] font-medium text-fg">Default Line Items</label>
              <button type="button" (click)="addLine()"
                class="flex items-center gap-1 rounded-[5px] px-2 py-1 text-[11px] font-medium text-primary hover:bg-primary-bg">
                <app-icon name="plus" [size]="3" /> Add Line
              </button>
            </div>
            @if (form.lines.length === 0) {
              <p class="rounded-[5px] border border-dashed border-border px-4 py-3 text-center text-[12px] text-fg-muted">
                No line items — contracts can have lines added at creation time
              </p>
            } @else {
              <div class="overflow-x-auto rounded-[5px] border border-border">
                <table class="w-full text-[12px]">
                  <thead>
                    <tr class="border-b border-border bg-surface-hover">
                      <th class="px-3 py-2 text-left font-medium text-fg-muted">Description</th>
                      <th class="px-3 py-2 text-right font-medium text-fg-muted w-20">Qty</th>
                      <th class="px-3 py-2 text-right font-medium text-fg-muted w-28">Unit Price</th>
                      <th class="w-8"></th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (line of form.lines; track $index) {
                      <tr class="border-b border-border last:border-0">
                        <td class="px-3 py-1.5">
                          <input type="text" [(ngModel)]="line.description" placeholder="Item description"
                            class="w-full bg-transparent text-fg outline-none placeholder:text-fg-subtle" />
                        </td>
                        <td class="px-3 py-1.5">
                          <input type="number" [(ngModel)]="line.qty"
                            class="w-full bg-transparent text-right text-fg outline-none tabular-nums" />
                        </td>
                        <td class="px-3 py-1.5">
                          <input type="number" [(ngModel)]="line.unitPrice"
                            class="w-full bg-transparent text-right text-fg outline-none tabular-nums" />
                        </td>
                        <td class="px-2 py-1.5">
                          <button type="button" (click)="removeLine($index)"
                            class="text-fg-subtle hover:text-danger">
                            <app-icon name="x" [size]="3.5" />
                          </button>
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </div>
        </div>

        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="showModal = false">Cancel</app-button>
          <app-button [loading]="saving()" [disabled]="saving() || !form.name.trim()" (click)="save()">
            {{ editId ? 'Save Changes' : 'Create Template' }}
          </app-button>
        </div>
      </app-modal>
    }

    <!-- Delete confirm -->
    @if (deleteId()) {
      <app-modal title="Delete Template" icon="trash" (close)="deleteId.set(null)" maxWidth="400px">
        <p class="text-[14px] text-fg">Are you sure you want to delete this template? Existing contracts are not affected.</p>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="deleteId.set(null)">Cancel</app-button>
          <app-button variant="danger" [disabled]="acting()" (click)="doDelete()">Delete</app-button>
        </div>
      </app-modal>
    }
  `,
})
export class ContractTemplatesComponent implements OnInit {
  private svc = inject(ContractsService);
  private toast = inject(ToastService);

  templates = signal<ContractTemplate[]>([]);
  loading = signal(true);
  search = signal('');
  showModal = false;
  readonly starters = STARTERS;
  saving = signal(false);
  editId: string | null = null;
  deleteId = signal<string | null>(null);
  acting = signal(false);

  form: CreateContractTemplateRequest & { lines: LineForm[] } = blankForm();

  readonly filtered = computed(() => {
    const q = this.search().toLowerCase().trim();
    return q
      ? this.templates().filter(t => t.name.toLowerCase().includes(q) || t.contractType.toLowerCase().includes(q))
      : this.templates();
  });

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try { this.templates.set(await this.svc.getAllTemplates()); }
    finally { this.loading.set(false); }
  }

  openNew() {
    this.editId = null;
    this.form = blankForm();
    this.showModal = true;
  }

  useStarter(s: StarterTemplate) {
    this.editId = null;
    this.form = {
      name: s.label, description: s.description,
      contractType: s.contractType, defaultNotes: s.notes,
      renewalAlertDays: 30, defaultValue: 0,
      lines: s.lines.map(l => ({ ...l })),
    };
    this.showModal = true;
  }

  openEdit(t: ContractTemplate) {
    this.editId = t.id;
    this.form = {
      name: t.name, description: t.description, contractType: t.contractType,
      defaultNotes: t.defaultNotes, renewalAlertDays: t.renewalAlertDays,
      defaultValue: t.defaultValue,
      lines: t.lines.map(l => ({ description: l.description, qty: l.qty, unitPrice: l.unitPrice }))
    };
    this.showModal = true;
  }

  async duplicate(t: ContractTemplate) {
    try {
      await this.svc.createTemplate({
        name: t.name + ' (copy)', description: t.description, contractType: t.contractType,
        defaultNotes: t.defaultNotes, renewalAlertDays: t.renewalAlertDays,
        defaultValue: t.defaultValue,
        lines: t.lines.map(l => ({ description: l.description, qty: l.qty, unitPrice: l.unitPrice }))
      });
      this.toast.success('Template duplicated.');
      await this.load();
    } catch { this.toast.error('Failed to duplicate template.'); }
  }

  addLine() { this.form.lines.push({ description: '', qty: 1, unitPrice: 0 }); }
  removeLine(i: number) { this.form.lines.splice(i, 1); }

  async save() {
    this.saving.set(true);
    try {
      const payload: CreateContractTemplateRequest = {
        name: this.form.name.trim(),
        description: this.form.description?.trim() || null,
        contractType: this.form.contractType,
        defaultNotes: this.form.defaultNotes?.trim() || null,
        renewalAlertDays: this.form.renewalAlertDays,
        defaultValue: this.form.defaultValue,
        lines: this.form.lines.filter(l => l.description.trim())
      };
      if (this.editId) await this.svc.updateTemplate(this.editId, payload);
      else await this.svc.createTemplate(payload);
      this.toast.success(this.editId ? 'Template updated.' : 'Template created.');
      this.showModal = false;
      await this.load();
    } catch { this.toast.error('Failed to save template.'); }
    finally { this.saving.set(false); }
  }

  confirmDelete(id: string) { this.deleteId.set(id); }

  async doDelete() {
    const id = this.deleteId();
    if (!id) return;
    this.acting.set(true);
    try {
      await this.svc.deleteTemplate(id);
      this.toast.success('Template deleted.');
      this.deleteId.set(null);
      await this.load();
    } catch { this.toast.error('Failed to delete template.'); }
    finally { this.acting.set(false); }
  }

  typeTone(type: string): 'primary' | 'warning' | 'neutral' {
    if (type === 'Service' || type === 'Sales') return 'primary';
    if (type === 'Purchase') return 'warning';
    return 'neutral';
  }
}
