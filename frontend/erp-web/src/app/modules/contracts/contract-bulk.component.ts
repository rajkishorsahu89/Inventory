import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { ContractsService, ContractTemplate, BulkPartyRequest } from './contracts.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';

const CONTRACT_TYPES: SelectOption[] = [
  { label: 'Service', value: 'Service' },
  { label: 'Employment', value: 'Employment' },
  { label: 'Vendor', value: 'Vendor' },
  { label: 'Lease', value: 'Lease' },
  { label: 'NDA', value: 'NDA' },
  { label: 'Other', value: 'Other' },
];

const PARTY_TYPES: SelectOption[] = [
  { label: 'Customer', value: 'Customer' },
  { label: 'Supplier', value: 'Supplier' },
  { label: 'Employee', value: 'Employee' },
  { label: 'Other', value: 'Other' },
];

@Component({
  selector: 'app-contract-bulk',
  standalone: true,
  imports: [FormsModule, RouterModule, PageHeaderComponent, ButtonComponent, CardComponent,
    SkeletonComponent, IconComponent, SelectComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Bulk Contract Generation" subtitle="Create contracts for multiple parties at once from a template." />

      <!-- Step 1: Template & Type -->
      <app-card>
        <div class="border-b border-border px-5 py-3.5">
          <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">1. Contract Settings</h2>
        </div>
        <div class="p-5">
          @if (loadingTemplates()) {
            <app-skeleton [rows]="2" />
          } @else {
            <div class="grid gap-5 sm:grid-cols-2">
              <app-select label="Template (optional)" [options]="templateOptions()" [(ngModel)]="selectedTemplateId" name="template" />
              <app-select label="Contract Type *" [options]="contractTypeOptions" [(ngModel)]="contractType" name="contractType" />
              <app-select label="Party Type *" [options]="partyTypeOptions" [(ngModel)]="partyType" name="partyType" />
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Start Date *</label>
                <input type="date" [(ngModel)]="startDate" name="startDate"
                  class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">End Date</label>
                <input type="date" [(ngModel)]="endDate" name="endDate"
                  class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Default Value (₹)</label>
                <input type="number" [(ngModel)]="defaultValue" name="defaultValue" placeholder="0"
                  class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
              </div>
            </div>
          }
        </div>
      </app-card>

      <!-- Step 2: Parties -->
      <app-card>
        <div class="flex items-center justify-between border-b border-border px-5 py-3.5">
          <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">2. Parties ({{ parties().length }})</h2>
          <app-button variant="secondary" size="sm" (click)="addParty()">
            <app-icon name="plus" [size]="3.5" /> Add Party
          </app-button>
        </div>
        <div class="p-5 space-y-3">
          @if (parties().length === 0) {
            <p class="text-center py-6 text-[13px] text-fg-muted">No parties added. Click "Add Party" to begin.</p>
          }
          @for (p of parties(); track $index; let i = $index) {
            <div class="flex items-center gap-3">
              <div class="flex-1">
                <input type="text" [ngModel]="p.partyName" (ngModelChange)="updatePartyName(i, $event)"
                  [placeholder]="'Party name ' + (i + 1)"
                  class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
              </div>
              <app-button variant="ghost" size="sm" (click)="removeParty(i)">
                <app-icon name="x" [size]="3.5" class="text-danger" />
              </app-button>
            </div>
          }
        </div>
      </app-card>

      <!-- Generate -->
      <div class="flex items-center justify-between">
        <p class="text-[13px] text-fg-muted">
          Will generate <strong class="text-fg">{{ parties().length }}</strong> contract{{ parties().length !== 1 ? 's' : '' }}.
        </p>
        <div class="flex gap-2">
          <app-button variant="secondary" routerLink="/contracts/list">Cancel</app-button>
          <app-button [loading]="generating()"
            [disabled]="generating() || !canGenerate()"
            (click)="generate()">
            <app-icon name="sparkle" [size]="3.5" /> Generate {{ parties().length }} Contract{{ parties().length !== 1 ? 's' : '' }}
          </app-button>
        </div>
      </div>
    </div>
  `,
})
export class ContractBulkComponent implements OnInit {
  private svc = inject(ContractsService);
  private toast = inject(ToastService);
  private router = inject(Router);

  loadingTemplates = signal(true);
  templates = signal<ContractTemplate[]>([]);
  templateOptions = computed<SelectOption[]>(() => [
    { label: '— No template —', value: '' },
    ...this.templates().map(t => ({ label: t.name, value: t.id })),
  ]);

  contractTypeOptions = CONTRACT_TYPES;
  partyTypeOptions = PARTY_TYPES;

  selectedTemplateId = '';
  contractType = 'Service';
  partyType = 'Customer';
  startDate = new Date().toISOString().slice(0, 10);
  endDate = '';
  defaultValue = 0;

  parties = signal<BulkPartyRequest[]>([]);
  generating = signal(false);

  canGenerate() {
    return this.parties().length > 0
      && this.parties().every(p => p.partyName.trim())
      && this.startDate
      && this.contractType;
  }

  async ngOnInit() {
    try { this.templates.set(await this.svc.getAllTemplates()); }
    catch { /* non-critical */ }
    finally { this.loadingTemplates.set(false); }
  }

  addParty() { this.parties.update(p => [...p, { partyId: null, partyName: '' }]); }

  updatePartyName(i: number, name: string) {
    this.parties.update(p => { const copy = [...p]; copy[i] = { ...copy[i], partyName: name }; return copy; });
  }

  removeParty(i: number) { this.parties.update(p => p.filter((_, idx) => idx !== i)); }

  async generate() {
    if (!this.canGenerate()) return;
    this.generating.set(true);
    try {
      const result = await this.svc.bulkCreate({
        templateId: this.selectedTemplateId || null,
        contractType: this.contractType,
        startDate: this.startDate,
        endDate: this.endDate || null,
        value: this.defaultValue,
        renewalAlertDays: 30,
        notes: null,
        partyType: this.partyType,
        parties: this.parties(),
        lines: [],
      });
      this.toast.success(`${result.count} contracts created.`);
      this.router.navigate(['/contracts/list']);
    } catch { this.toast.error('Failed to generate contracts.'); }
    finally { this.generating.set(false); }
  }
}
