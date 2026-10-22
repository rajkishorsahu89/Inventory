import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ProjectService, TimeEntryDto, LogTimeRequest, Project } from './project.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import type { BadgeTone } from '../../shared/components/badge.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-project-time-tracking',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, CurrencyPipe, DecimalPipe, StatCardComponent, TableToolbarComponent, BadgeComponent, ButtonComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, InputComponent, OrgCurrencyPipe],
  templateUrl: './project-time-tracking.component.html',
})
export class ProjectTimeTrackingComponent implements OnInit {
  private readonly svc = inject(ProjectService);

  entries = signal<TimeEntryDto[]>([]);
  projects = signal<Project[]>([]);
  loading = signal(true);
  search = signal('');
  showModal = signal(false);
  saving = signal(false);
  actingId = signal<string | null>(null);
  error = signal<string | null>(null);

  form = { projectId: '', projectName: '', employeeName: '', entryDate: '', hours: 0, description: '', isBillable: false, billingRate: null as number | null };

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.entries().filter(e =>
      e.projectName.toLowerCase().includes(q) ||
      e.employeeName.toLowerCase().includes(q) ||
      e.description.toLowerCase().includes(q));
  });

  totalHours = computed(() => this.entries().reduce((s, e) => s + e.hours, 0));
  billableHours = computed(() => this.entries().filter(e => e.isBillable).reduce((s, e) => s + e.hours, 0));
  billableAmount = computed(() => this.entries().reduce((s, e) => s + e.billableAmount, 0));
  approvedCount = computed(() => this.entries().filter(e => e.status === 'Approved').length);

  async ngOnInit() {
    const [, ps] = await Promise.all([this.load(), this.svc.getAll()]);
    this.projects.set(ps);
    this.loading.set(false);
  }

  private async load() { this.entries.set(await this.svc.getAllTimeEntries()); }

  openModal() {
    this.form = { projectId: '', projectName: '', employeeName: '', entryDate: new Date().toISOString().slice(0, 10), hours: 0, description: '', isBillable: false, billingRate: null };
    this.error.set(null);
    this.showModal.set(true);
  }

  onProjectChange(id: string) {
    const p = this.projects().find(pr => pr.id === id);
    if (p) { this.form.projectId = p.id; this.form.projectName = p.name; }
  }

  async save() {
    if (!this.form.projectId || !this.form.employeeName || this.form.hours <= 0 || !this.form.description) {
      this.error.set('Project, employee, hours and description are required.');
      return;
    }
    this.saving.set(true);
    try {
      const r: LogTimeRequest = { projectId: this.form.projectId, projectName: this.form.projectName, employeeName: this.form.employeeName, entryDate: this.form.entryDate, hours: this.form.hours, description: this.form.description, isBillable: this.form.isBillable, billingRate: this.form.isBillable ? this.form.billingRate : null };
      await this.svc.logTime(this.form.projectId, r);
      await this.load();
      this.showModal.set(false);
    } catch { this.error.set('Failed to log time.'); }
    finally { this.saving.set(false); }
  }

  async approve(id: string) { this.actingId.set(id); try { await this.svc.approveTimeEntry(id); await this.load(); } finally { this.actingId.set(null); } }
  async remove(id: string) { this.actingId.set(id); try { await this.svc.deleteTimeEntry(id); await this.load(); } finally { this.actingId.set(null); } }

  tone(status: string): BadgeTone { return status === 'Approved' ? 'success' : 'neutral'; }
}
