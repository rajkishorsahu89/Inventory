import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import { ProjectService, Project, ProjectBillingSummary } from './project.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

interface BillingRow extends ProjectBillingSummary {
  status: string;
}

@Component({
  selector: 'app-project-billing-report',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, DecimalPipe, StatCardComponent, TableToolbarComponent, PageHeaderComponent, SkeletonComponent, OrgCurrencyPipe],
  templateUrl: './project-billing-report.component.html',
})
export class ProjectBillingReportComponent implements OnInit {
  private readonly svc = inject(ProjectService);

  rows = signal<BillingRow[]>([]);
  loading = signal(true);
  search = signal('');
  error = signal<string | null>(null);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.rows().filter(r => r.projectName.toLowerCase().includes(q));
  });

  totalHours = computed(() => this.rows().reduce((s, r) => s + r.totalHours, 0));
  totalBillable = computed(() => this.rows().reduce((s, r) => s + r.billableHours, 0));
  totalAmount = computed(() => this.rows().reduce((s, r) => s + r.billableAmount, 0));
  activeProjects = computed(() => this.rows().filter(r => r.entryCount > 0).length);

  async ngOnInit() {
    try {
      const projects = await this.svc.getAll();
      const summaries = await Promise.all(
        projects.map(p =>
          this.svc.getBillingSummary(p.id)
            .then(s => ({ ...s, status: p.status } as BillingRow))
            .catch(() => ({
              projectId: p.id, projectName: p.name, totalHours: 0,
              billableHours: 0, billableAmount: 0, entryCount: 0, status: p.status,
            } as BillingRow))
        )
      );
      this.rows.set(summaries.sort((a, b) => b.billableAmount - a.billableAmount));
    } catch {
      this.error.set('Failed to load billing report.');
    } finally {
      this.loading.set(false);
    }
  }
}
