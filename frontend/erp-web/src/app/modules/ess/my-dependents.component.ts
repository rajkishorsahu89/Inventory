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
import { AddDependentRequest, EmployeeDependent } from '../hr/employees/employee.service';
import { EssService } from './ess.service';
import { DatePipe } from '@angular/common';

@Component({
  selector: 'app-my-dependents',
  standalone: true,
  imports: [DatePipe, FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="My Dependents" subtitle="Family members covered under your benefits">
        <app-button (click)="openAdd()">
          <app-icon name="plus" [size]="3.5" />
          Add dependent
        </app-button>
      </app-page-header>

      <app-card>
        <div class="p-5">
          @if (loading()) {
            <app-skeleton [rows]="3" />
          } @else if (dependents().length === 0) {
            <app-empty-state icon="users" title="No dependents added" description="Add your spouse, children, or other family members." />
          } @else {
            <div class="space-y-2">
              @for (dep of dependents(); track dep.id) {
                <div class="flex items-center justify-between rounded-xl border border-border px-4 py-3">
                  <div class="flex items-center gap-3">
                    <span class="flex size-8 shrink-0 items-center justify-center rounded-lg bg-primary-bg text-primary">
                      <app-icon name="user-circle" [size]="4" />
                    </span>
                    <div>
                      <p class="text-[13px] font-medium text-fg">{{ dep.name }}</p>
                      <p class="text-[11px] text-fg-muted">
                        {{ dep.relationship }}
                        @if (dep.dateOfBirth) { · DOB: {{ dep.dateOfBirth | date: 'mediumDate' }} }
                        @if (dep.gender) { · {{ dep.gender }} }
                      </p>
                    </div>
                  </div>
                  <div class="flex items-center gap-1">
                    <button type="button" (click)="openEdit(dep)"
                      class="rounded-[3px] p-1.5 text-fg-muted hover:bg-surface-hover hover:text-fg">
                      <app-icon name="edit" [size]="4" />
                    </button>
                    <button type="button" (click)="remove(dep)"
                      [disabled]="deletingId() === dep.id"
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
      <app-modal [title]="editingId() ? 'Edit Dependent' : 'Add Dependent'" icon="users" (close)="showModal.set(false)">
        <div class="grid gap-4">
          <div>
            <label class="mb-1 block text-[11px] font-medium text-fg">Name</label>
            <input [(ngModel)]="form.name" placeholder="Full name"
              class="w-full rounded-xl border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg placeholder:text-fg-subtle transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10" />
          </div>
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
          <div class="grid grid-cols-2 gap-3">
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">Date of birth</label>
              <input type="date" [(ngModel)]="form.dateOfBirth"
                class="w-full rounded-xl border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">Gender</label>
              <div class="relative">
                <select [(ngModel)]="form.gender"
                  class="w-full appearance-none rounded-xl border border-border bg-surface-hover py-1.5 pl-3 pr-9 text-[13px] text-fg transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10">
                  <option [ngValue]="null">— select —</option>
                  <option>Male</option><option>Female</option><option>Other</option>
                </select>
                <app-icon name="chevron-down" [size]="3.5" class="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-fg-subtle" />
              </div>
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
export class MyDependentsComponent implements OnInit {
  private readonly essService = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  dependents = signal<EmployeeDependent[]>([]);
  showModal = signal(false);
  editingId = signal<string | null>(null);
  saving = signal(false);
  deletingId = signal<string | null>(null);
  form: AddDependentRequest = { name: '', relationship: 'Spouse', dateOfBirth: null, gender: null };

  async ngOnInit(): Promise<void> {
    this.dependents.set(await this.essService.getMyDependents());
    this.loading.set(false);
  }

  openAdd(): void {
    this.editingId.set(null);
    this.form = { name: '', relationship: 'Spouse', dateOfBirth: null, gender: null };
    this.showModal.set(true);
  }

  openEdit(dep: EmployeeDependent): void {
    this.editingId.set(dep.id);
    this.form = { name: dep.name, relationship: dep.relationship, dateOfBirth: dep.dateOfBirth, gender: dep.gender };
    this.showModal.set(true);
  }

  async save(): Promise<void> {
    if (!this.form.name.trim()) return;
    this.saving.set(true);
    try {
      const editId = this.editingId();
      if (editId) {
        await this.essService.updateMyDependent(editId, this.form);
      } else {
        await this.essService.addMyDependent(this.form);
      }
      this.dependents.set(await this.essService.getMyDependents());
      this.showModal.set(false);
      this.toast.success(editId ? 'Dependent updated.' : 'Dependent added.');
    } catch {
      this.toast.error('Could not save this dependent.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(dep: EmployeeDependent): Promise<void> {
    this.deletingId.set(dep.id);
    try {
      await this.essService.deleteMyDependent(dep.id);
      this.dependents.update((list) => list.filter((d) => d.id !== dep.id));
      this.toast.success('Dependent removed.');
    } catch {
      this.toast.error('Could not remove this dependent.');
    } finally {
      this.deletingId.set(null);
    }
  }
}
