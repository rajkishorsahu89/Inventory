import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/toast/toast.service';
import { OrgUser, UsersService } from './users.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    PaginationComponent,
    SkeletonComponent,
    StatCardComponent,
  ],
  templateUrl: './users.component.html',
})
export class UsersComponent implements OnInit {
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthService);

  users = signal<OrgUser[]>([]);
  loading = signal(true);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedUsers = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.users().slice(start, start + this.pageSize);
  });

  readonly activeCount = computed(() => this.users().filter(u => u.isActive).length);
  readonly inactiveCount = computed(() => this.users().filter(u => !u.isActive).length);

  resettingId = signal<string | null>(null);
  readonly resettingUser = computed(() => this.users().find(u => u.id === this.resettingId()) ?? null);
  newPassword = '';
  saving = signal(false);
  togglingId = signal<string | null>(null);

  initials(user: OrgUser): string {
    return `${user.firstName[0] ?? ''}${user.lastName[0] ?? ''}`.toUpperCase();
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.users.set(await this.usersService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startReset(user: OrgUser): void {
    this.resettingId.set(user.id);
    this.newPassword = '';
  }

  cancelReset(): void {
    this.resettingId.set(null);
    this.newPassword = '';
  }

  async confirmReset(user: OrgUser): Promise<void> {
    this.saving.set(true);
    try {
      await this.usersService.resetPassword(user.id, this.newPassword);
      this.resettingId.set(null);
      this.newPassword = '';
      this.toast.success(`Password reset for ${user.email}.`);
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not reset this password.');
    } finally {
      this.saving.set(false);
    }
  }

  async toggleActive(user: OrgUser): Promise<void> {
    this.togglingId.set(user.id);
    try {
      if (user.isActive) {
        await this.usersService.deactivate(user.id);
        this.toast.success(`Deactivated ${user.email}. They've been signed out everywhere.`);
      } else {
        await this.usersService.reactivate(user.id);
        this.toast.success(`Reactivated ${user.email}.`);
      }
      this.users.update((list) => list.map((u) => (u.id === user.id ? { ...u, isActive: !u.isActive } : u)));
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? `Could not ${user.isActive ? 'deactivate' : 'reactivate'} this user.`);
    } finally {
      this.togglingId.set(null);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
