import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Lead, LeadService } from './lead.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  New: 'neutral',
  Contacted: 'primary',
  Qualified: 'success',
  Unqualified: 'danger',
  Converted: 'warning',
};

@Component({
  selector: 'app-leads',
  standalone: true,
  imports: [RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './leads.component.html',
})
export class LeadsComponent implements OnInit {
  private readonly leadService = inject(LeadService);
  private readonly toast = inject(ToastService);

  leads = signal<Lead[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.leads.set(await this.leadService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  async qualify(lead: Lead): Promise<void> {
    this.actingId.set(lead.id);
    try {
      await this.leadService.qualify(lead.id);
      this.toast.success(`${lead.firstName} ${lead.lastName} marked as qualified.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not qualify this lead.');
    } finally {
      this.actingId.set(null);
    }
  }

  async disqualify(lead: Lead): Promise<void> {
    this.actingId.set(lead.id);
    try {
      await this.leadService.disqualify(lead.id);
      this.toast.info(`${lead.firstName} ${lead.lastName} marked as unqualified.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not disqualify this lead.');
    } finally {
      this.actingId.set(null);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
