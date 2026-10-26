import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MaintenanceService, MaintenanceWorkOrder } from './maintenance.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';

@Component({
  selector: 'app-maintenance-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, PageHeaderComponent, StatCardComponent],
  templateUrl: './maintenance-dashboard.component.html',
})
export class MaintenanceDashboardComponent implements OnInit {
  private svc = inject(MaintenanceService);
  workOrders = signal<MaintenanceWorkOrder[]>([]);
  loading = signal(true);

  open = computed(() => this.workOrders().filter(w => w.status === 'Open').length);
  inProgress = computed(() => this.workOrders().filter(w => w.status === 'InProgress').length);
  completed = computed(() => this.workOrders().filter(w => w.status === 'Completed').length);
  critical = computed(() => this.workOrders().filter(w => w.priority === 'Critical' && w.status !== 'Completed').length);

  async ngOnInit() {
    try { this.workOrders.set(await this.svc.getWorkOrders()); }
    finally { this.loading.set(false); }
  }
}
