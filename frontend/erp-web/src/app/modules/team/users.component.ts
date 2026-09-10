import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { OrgUser, UsersService } from './users.service';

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
    SkeletonComponent,
  ],
  templateUrl: './users.component.html',
})
export class UsersComponent implements OnInit {
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);

  users = signal<OrgUser[]>([]);
  loading = signal(true);

  resettingId = signal<string | null>(null);
  newPassword = '';
  saving = signal(false);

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

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
