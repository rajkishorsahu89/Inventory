import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import {
  ALL_MODULE_CODES,
  AdminService,
  ModuleEntitlement,
  Subscription,
} from '../../core/admin/admin.service';
import { ButtonComponent } from '../../shared/button.component';
import { InputComponent } from '../../shared/input.component';

@Component({
  selector: 'app-organisation-detail',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, ButtonComponent, InputComponent],
  templateUrl: './organisation-detail.component.html',
})
export class OrganisationDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly adminService = inject(AdminService);
  protected readonly auth = inject(AuthService);

  readonly moduleCodes = ALL_MODULE_CODES;
  organisationId = '';

  loading = signal(true);
  entitlements = signal<ModuleEntitlement[]>([]);
  subscription = signal<Subscription | null>(null);

  orgName = computed(() => this.subscription()?.orgName ?? this.organisationId);
  activeModuleCount = computed(() => this.entitlements().filter(e => e.isActive).length);

  togglingModule = signal<string | null>(null);
  pendingToggleModule = signal<string | null>(null);
  extendingTrial = signal(false);
  additionalDays = 14;

  updatingSubscription = signal(false);
  showCancelConfirm = signal(false);
  showReactivateConfirm = signal(false);

  async ngOnInit(): Promise<void> {
    this.organisationId = this.route.snapshot.paramMap.get('id')!;
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [entitlements, subscription] = await Promise.all([
        this.adminService.getEntitlements(this.organisationId),
        this.adminService.getSubscription(this.organisationId),
      ]);
      this.entitlements.set(entitlements);
      this.subscription.set(subscription);
    } finally {
      this.loading.set(false);
    }
  }

  isActive(moduleCode: string): boolean {
    return this.entitlements().find((e) => e.moduleCode === moduleCode)?.isActive ?? false;
  }

  async confirmToggleModule(): Promise<void> {
    const code = this.pendingToggleModule();
    if (!code) return;
    this.togglingModule.set(code);
    try {
      if (this.isActive(code)) {
        await this.adminService.deactivateModule(this.organisationId, code);
      } else {
        await this.adminService.activateModule(this.organisationId, code);
      }
      this.pendingToggleModule.set(null);
      await this.refresh();
    } finally {
      this.togglingModule.set(null);
    }
  }

  async extendTrial(): Promise<void> {
    this.extendingTrial.set(true);
    try {
      await this.adminService.extendTrial(this.organisationId, this.additionalDays);
      await this.refresh();
    } finally {
      this.extendingTrial.set(false);
    }
  }

  async activateSubscription(): Promise<void> {
    this.updatingSubscription.set(true);
    try {
      await this.adminService.activateSubscription(this.organisationId);
      await this.refresh();
    } finally {
      this.updatingSubscription.set(false);
    }
  }

  async suspendSubscription(): Promise<void> {
    this.updatingSubscription.set(true);
    try {
      await this.adminService.suspendSubscription(this.organisationId);
      await this.refresh();
    } finally {
      this.updatingSubscription.set(false);
    }
  }

  async confirmCancel(): Promise<void> {
    this.updatingSubscription.set(true);
    try {
      await this.adminService.cancelSubscription(this.organisationId);
      this.showCancelConfirm.set(false);
      await this.refresh();
    } finally {
      this.updatingSubscription.set(false);
    }
  }

  async confirmReactivate(): Promise<void> {
    this.updatingSubscription.set(true);
    try {
      await this.adminService.reactivateSubscription(this.organisationId);
      this.showReactivateConfirm.set(false);
      await this.refresh();
    } finally {
      this.updatingSubscription.set(false);
    }
  }
}
