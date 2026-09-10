import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { OrgUser, UsersService } from './users.service';

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './users.component.html',
})
export class UsersComponent implements OnInit {
  private readonly usersService = inject(UsersService);

  users = signal<OrgUser[]>([]);
  loading = signal(true);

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
}
