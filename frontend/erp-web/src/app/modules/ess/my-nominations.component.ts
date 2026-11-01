import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { AddNominationRequest, EmployeeNomination } from '../hr/employees/employee.service';
import { EssService } from './ess.service';
import { DatePipe } from '@angular/common';

@Component({
  selector: 'app-my-nominations',
  standalone: true,
  imports: [DatePipe, FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="PF / Gratuity Nominations" subtitle="Nominees who receive your PF and gratuity benefits">
        <app-button (click)="openAdd()">
          <app-icon name="plus" [size]="3.5" />
          Add nominee
        </app-button>
      </app-page-header>

      <app-card>
        <div class="p-5">
          @if (loading()) {
            <app-skeleton [rows]="3" />
          } @else if (nominations().length === 0) {
            <app-empty-state icon="award" title="No nominees added" description="Add nominees to specify who receives your PF and gratuity." />
          } @else {
            <div class="space-y-2">
              @for (nom of nominations(); track nom.id) {
                <div class="flex items-center justify-between rounded-xl border border-border px-4 py-3">
                  <div class="flex items-center gap-3">
                    <span class="flex size-8 shrink-0 items-center justify-center rounded-lg bg-accent-bg text-accent">
                      <app-icon name="award" [size]="4" />
                    </span>
                    <div>
                      <div class="flex items-center gap-2">
                        <p class="text-[13px] font-medium text-fg">{{ nom.name }}</p>
                        <span class="rounded-md bg-primary-bg px-1.5 py-0.5 text-[10px] font-medium text-primary">{{ nom.nominationType }}</span>
                      </div>
                      <p class="text-[11px] text-fg-muted">
                        {{ nom.relationship }} · {{ nom.sharePercentage }}% share
                        @if (nom.dateOfBirth) { · DOB: {{ nom.dateOfBirth | date: 'mediumDate' }} }
                      </p>
                    </div>
                  </div>
                  <div class="flex items-center gap-1">
                    <button type="button" (click)="openEdit(nom)"
                      class="rounded-[3px] p-1.5 text-fg-muted hover:bg-surface-hover hover:text-fg">
                      <app-icon name="edit" [size]="4" />
                    </button>
                    <button type="button" (click)="remove(nom)"
                      [disabled]="deletingId() === nom.id"
                      class="rounded-[3px] p-1.5 text-fg-muted hover:bg-danger-bg hover:text-danger disabled:opacity-40">
                      <app-icon name="trash" [size]="4" />
                    </button>
                  </div>
                </div>
              }
            </div>
          }
        </div>
      </app-card>
    </div>

    @if (showModal()) {
      <app-modal [title]="editingId() ? 'Edit Nominee' : 'Add Nominee'" icon="award" (close)="showModal.set(false)">
        <div class="grid gap-4">
          <div>
            <label class="mb-1 block text-[11px] font-medium text-fg">Name</label>
            <input [(ngModel)]="form.name" placeholder="Full name"
              class="w-full rounded-xl border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg placeholder:text-fg-subtle transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">Relationship</label>
              <div class="relative">
                <select [(ngModel)]="form.relationship"
                  class="w-full appearance-none rounded-xl border border-border bg-surface-hover py-1.5 pl-3 pr-9 text-[13px] text-fg transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10">
                  <option>Spouse</option><option>Child</option><option>Parent</option><option>Sibling</option><option>Other</option>
                </select>
                <app-icon name="chevron-down" [size]="3.5" class="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-fg-subtle" />
              </div>
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">Nomination type</label>
              <div class="relative">
                <select [(ngModel)]="form.nominationType"
                  class="w-full appearance-none rounded-xl border border-border bg-surface-hover py-1.5 pl-3 pr-9 text-[13px] text-fg transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10">
                  <option>PF</option><option>Gratuity</option><option>Both</option>
                </select>
                <app-icon name="chevron-down" [size]="3.5" class="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-fg-subtle" />
              </div>
            </div>
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">Share %</label>
              <input type="number" min="1" max="100" [(ngModel)]="form.sharePercentage"
                class="w-full rounded-xl border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg placeholder:text-fg-subtle transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">Date of birth</label>
              <input type="date" [(ngModel)]="form.dateOfBirth"
                class="w-full rounded-xl border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <app-button variant="secondary" (click)="showModal.set(false)">Cancel</app-button>
            <app-button [loading]="saving()" [disabled]="saving() || !form.name.trim()" (click)="save()">Save</app-button>
          </div>
        </div>
      </app-modal>
    }
  `,
})
export class MyNominationsComponent implements OnInit {
  private readonly essService = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  nominations = signal<EmployeeNomination[]>([]);
  showModal = signal(false);
  editingId = signal<string | null>(null);
  saving = signal(false);
  deletingId = signal<string | null>(null);
  form: AddNominationRequest = { name: '', relationship: 'Spouse', sharePercentage: 100, nominationType: 'PF', dateOfBirth: null };

  async ngOnInit(): Promise<void> {
    this.nominations.set(await this.essService.getMyNominations());
    this.loading.set(false);
  }

  openAdd(): void {
    this.editingId.set(null);
    this.form = { name: '', relationship: 'Spouse', sharePercentage: 100, nominationType: 'PF', dateOfBirth: null };
    this.showModal.set(true);
  }

  openEdit(nom: EmployeeNomination): void {
    this.editingId.set(nom.id);
    this.form = { name: nom.name, relationship: nom.relationship, sharePercentage: nom.sharePercentage, nominationType: nom.nominationType, dateOfBirth: nom.dateOfBirth };
    this.showModal.set(true);
  }

  async save(): Promise<void> {
    if (!this.form.name.trim()) return;
    this.saving.set(true);
    try {
      const editId = this.editingId();
      if (editId) {
        await this.essService.updateMyNomination(editId, this.form);
      } else {
        await this.essService.addMyNomination(this.form);
      }
      this.nominations.set(await this.essService.getMyNominations());
      this.showModal.set(false);
      this.toast.success(editId ? 'Nomination updated.' : 'Nomination added.');
    } catch {
      this.toast.error('Could not save this nomination.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(nom: EmployeeNomination): Promise<void> {
    this.deletingId.set(nom.id);
    try {
      await this.essService.deleteMyNomination(nom.id);
      this.nominations.update((list) => list.filter((n) => n.id !== nom.id));
      this.toast.success('Nomination removed.');
    } catch {
      this.toast.error('Could not remove this nomination.');
    } finally {
      this.deletingId.set(null);
    }
  }
}
