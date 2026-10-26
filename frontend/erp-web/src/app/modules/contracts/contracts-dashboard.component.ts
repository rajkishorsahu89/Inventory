import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ContractsService, ContractSummary } from './contracts.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { CardComponent } from '../../shared/components/card.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { IconComponent } from '../../shared/components/icon.component';

@Component({
  selector: 'app-contracts-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, PageHeaderComponent, CardComponent, StatCardComponent, IconComponent],
  templateUrl: './contracts-dashboard.component.html',
})
export class ContractsDashboardComponent implements OnInit {
  private svc = inject(ContractsService);
  contracts: ContractSummary[] = [];
  expiring: ContractSummary[] = [];
  loading = true;

  get total() { return this.contracts.length; }
  get active() { return this.contracts.filter(c => c.status === 'Active').length; }
  get draft() { return this.contracts.filter(c => c.status === 'Draft').length; }
  get totalValue() { return this.contracts.filter(c => c.status === 'Active').reduce((s, c) => s + c.value, 0); }

  async ngOnInit() {
    try {
      [this.contracts, this.expiring] = await Promise.all([
        this.svc.getAll(),
        this.svc.getRenewalDue(30),
      ]);
    } finally { this.loading = false; }
  }
}
