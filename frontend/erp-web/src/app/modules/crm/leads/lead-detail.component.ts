import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Lead, LeadActivity, LeadService } from './lead.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  New: 'neutral',
  Contacted: 'primary',
  Qualified: 'success',
  Unqualified: 'danger',
  Converted: 'warning',
};

const ACTIVITY_TYPE_OPTIONS: SelectOption[] = [
  { value: 'Call', label: 'Call' },
  { value: 'Email', label: 'Email' },
  { value: 'Meeting', label: 'Meeting' },
  { value: 'Note', label: 'Note' },
];

function toLocalDateTimeInputValue(date: Date): string {
  const pad = (n: number) => n.toString().padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

@Component({
  selector: 'app-lead-detail',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, SelectComponent, SkeletonComponent,
  ],
  templateUrl: './lead-detail.component.html',
})
export class LeadDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly leadService = inject(LeadService);
  private readonly toast = inject(ToastService);

  readonly activityTypeOptions = ACTIVITY_TYPE_OPTIONS;
  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  lead = signal<Lead | null>(null);
  activities = signal<LeadActivity[]>([]);

  form = { type: 'Call', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
  logging = signal(false);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [lead, activities] = await Promise.all([
        this.leadService.getById(this.id),
        this.leadService.getActivities(this.id),
      ]);
      this.lead.set(lead);
      this.activities.set(activities);
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  async logActivity(): Promise<void> {
    if (!this.form.notes.trim()) return;

    this.logging.set(true);
    try {
      await this.leadService.logActivity(this.id, {
        type: this.form.type,
        notes: this.form.notes.trim(),
        occurredAt: new Date(this.form.occurredAt).toISOString(),
      });
      this.form = { type: 'Call', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
      await this.refresh();
      this.toast.success('Activity logged.');
    } catch {
      this.toast.error('Could not log this activity.');
    } finally {
      this.logging.set(false);
    }
  }
}
