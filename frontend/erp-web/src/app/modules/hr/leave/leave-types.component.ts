import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeavePolicy, LeavePolicyService } from './leave-policy.service';

const EMPTY_ID = '00000000-0000-0000-0000-000000000000';
const PAGE_SIZE = 20;

function emptyAddForm() {
  return { code: '', name: '', annualDays: 12, carryForwardLimit: 0 };
}

@Component({
  selector: 'app-leave-types',
  standalone: true,
  imports: [
    FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, PaginationComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './leave-types.component.html',
})
export class LeaveTypesComponent implements OnInit {
  private readonly leavePolicyService = inject(LeavePolicyService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Leave', routerLink: '/hr/leave' }, { label: 'Leave Types' }];

  policies = signal<LeavePolicy[]>([]);
  loading = signal(true);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedPolicies = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.policies().slice(start, start + this.pageSize);
  });

  addingPolicy = signal(false);
  savingNew = signal(false);
  newForm = emptyAddForm();

  editingCode = signal<string | null>(null);
  readonly editingPolicy = computed(() => this.policies().find(p => p.code === this.editingCode()) ?? null);
  readonly activeCount = computed(() => this.policies().filter(p => p.isActive).length);
  saving = signal(false);
  editForm = { name: '', annualDays: 0, carryForwardLimit: 0, isActive: true };

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.policies.set(await this.leavePolicyService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  async addPolicy(): Promise<void> {
    if (!this.newForm.code.trim() || !this.newForm.name.trim()) return;

    this.savingNew.set(true);
    try {
      await this.leavePolicyService.create({
        code: this.newForm.code.trim(),
        name: this.newForm.name.trim(),
        annualDays: Number(this.newForm.annualDays) || 0,
        carryForwardLimit: Number(this.newForm.carryForwardLimit) || 0,
      });
      this.newForm = emptyAddForm();
      this.addingPolicy.set(false);
      await this.refresh();
      this.toast.success('Leave type added.');
    } catch {
      this.toast.error('Could not add this leave type — the code may already be in use.');
    } finally {
      this.savingNew.set(false);
    }
  }

  startEdit(policy: LeavePolicy): void {
    this.editingCode.set(policy.code);
    this.editForm = { name: policy.name, annualDays: policy.annualDays, carryForwardLimit: policy.carryForwardLimit, isActive: policy.isActive };
  }

  cancelEdit(): void {
    this.editingCode.set(null);
  }

  async saveEdit(policy: LeavePolicy): Promise<void> {
    if (!this.editForm.name.trim()) return;

    this.saving.set(true);
    try {
      const request = {
        name: this.editForm.name.trim(),
        annualDays: Number(this.editForm.annualDays) || 0,
        carryForwardLimit: Number(this.editForm.carryForwardLimit) || 0,
        isActive: this.editForm.isActive,
      };
      if (policy.id === EMPTY_ID) {
        // Still a virtual built-in default (never persisted) — creating it
        // materializes it (and its sibling defaults) as real rows, see
        // CreateLeavePolicyCommandHandler. A new row always starts Active, so a
        // follow-up update is needed if the admin deactivated it in the same edit.
        const newId = await this.leavePolicyService.create({
          code: policy.code, name: request.name, annualDays: request.annualDays, carryForwardLimit: request.carryForwardLimit,
        });
        if (!request.isActive) {
          await this.leavePolicyService.update(newId, request);
        }
      } else {
        await this.leavePolicyService.update(policy.id, request);
      }
      this.editingCode.set(null);
      await this.refresh();
      this.toast.success('Leave type updated.');
    } catch {
      this.toast.error('Could not update this leave type.');
    } finally {
      this.saving.set(false);
    }
  }
}
