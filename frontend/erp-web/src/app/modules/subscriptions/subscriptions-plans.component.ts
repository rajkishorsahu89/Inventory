import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SubscriptionsService, SubscriptionPlan, CreatePlanRequest } from './subscriptions.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';

@Component({
  selector: 'app-subscriptions-plans',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent],
  templateUrl: './subscriptions-plans.component.html',
})
export class SubscriptionsPlansComponent implements OnInit {
  private svc = inject(SubscriptionsService);
  plans = signal<SubscriptionPlan[]>([]);
  loading = signal(true);
  showModal = false;
  saving = signal(false);
  editId: string | null = null;
  form: CreatePlanRequest = { name: '', description: null, billingCycle: 'Monthly', price: 0, trialDays: 0 };

  async ngOnInit() { await this.load(); }
  async load() {
    this.loading.set(true);
    try { this.plans.set(await this.svc.getPlans()); }
    finally { this.loading.set(false); }
  }
  openNew() {
    this.editId = null;
    this.form = { name: '', description: null, billingCycle: 'Monthly', price: 0, trialDays: 0 };
    this.showModal = true;
  }
  openEdit(p: SubscriptionPlan) {
    this.editId = p.id;
    this.form = { name: p.name, description: p.description, billingCycle: p.billingCycle, price: p.price, trialDays: p.trialDays };
    this.showModal = true;
  }
  async save() {
    this.saving.set(true);
    try {
      if (this.editId) await this.svc.updatePlan(this.editId, this.form);
      else await this.svc.createPlan(this.form);
      this.showModal = false;
      await this.load();
    } finally { this.saving.set(false); }
  }
  async toggle(id: string) { await this.svc.togglePlan(id); await this.load(); }
}
