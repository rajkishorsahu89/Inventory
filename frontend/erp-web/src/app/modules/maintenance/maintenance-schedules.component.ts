import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MaintenanceService, MaintenanceSchedule, CreateScheduleRequest } from './maintenance.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';

@Component({
  selector: 'app-maintenance-schedules',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent],
  templateUrl: './maintenance-schedules.component.html',
})
export class MaintenanceSchedulesComponent implements OnInit {
  private svc = inject(MaintenanceService);
  schedules = signal<MaintenanceSchedule[]>([]);
  loading = signal(true);
  showModal = false;
  saving = signal(false);
  editId: string | null = null;
  form: CreateScheduleRequest = { title: '', assetId: null, assetName: null, frequency: 'Monthly', nextDueDate: '', assignedTo: null, instructions: null };

  async ngOnInit() { await this.load(); }
  async load() {
    this.loading.set(true);
    try { this.schedules.set(await this.svc.getSchedules()); }
    finally { this.loading.set(false); }
  }
  openNew() {
    this.editId = null;
    this.form = { title: '', assetId: null, assetName: null, frequency: 'Monthly', nextDueDate: new Date().toISOString().slice(0, 10), assignedTo: null, instructions: null };
    this.showModal = true;
  }
  openEdit(s: MaintenanceSchedule) {
    this.editId = s.id;
    this.form = { title: s.title, assetId: s.assetId, assetName: s.assetName, frequency: s.frequency, nextDueDate: s.nextDueDate.slice(0, 10), assignedTo: s.assignedTo, instructions: s.instructions };
    this.showModal = true;
  }
  async save() {
    this.saving.set(true);
    try {
      if (this.editId) await this.svc.updateSchedule(this.editId, this.form);
      else await this.svc.createSchedule(this.form);
      this.showModal = false;
      await this.load();
    } finally { this.saving.set(false); }
  }
  async toggle(id: string) { await this.svc.toggleSchedule(id); await this.load(); }
  async remove(id: string) { if (confirm('Delete schedule?')) { await this.svc.deleteSchedule(id); await this.load(); } }
}
