import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../../shared/components/badge.component';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../../shared/components/empty-state.component';
import { IconComponent } from '../../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../../shared/components/stat-card.component';
import { ToastService } from '../../../../core/toast/toast.service';
import { EmailAccount, EmailService } from '../email.service';

@Component({
  selector: 'app-email-accounts',
  standalone: true,
  imports: [RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './email-accounts.component.html',
})
export class EmailAccountsComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly toast = inject(ToastService);

  accounts = signal<EmailAccount[]>([]);
  loading = signal(true);
  busyId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.accounts.set(await this.emailService.getAccounts());
    } finally {
      this.loading.set(false);
    }
  }

  async setDefault(account: EmailAccount): Promise<void> {
    this.busyId.set(account.id);
    try {
      await this.emailService.setDefaultAccount(account.id);
      await this.refresh();
    } finally {
      this.busyId.set(null);
    }
  }

  async delete(account: EmailAccount): Promise<void> {
    this.busyId.set(account.id);
    try {
      await this.emailService.deleteAccount(account.id);
      await this.refresh();
      this.toast.success('Email account deleted.');
    } finally {
      this.busyId.set(null);
    }
  }
}
