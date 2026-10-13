import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { PosDashboardDto, PosService } from './pos.service';

@Component({
  selector: 'app-pos-dashboard',
  standalone: true,
  imports: [ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './pos-dashboard.component.html',
})
export class PosDashboardComponent implements OnInit {
  private readonly posService = inject(PosService);
  readonly router = inject(Router);

  loading = signal(true);
  dashboard = signal<PosDashboardDto | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      this.dashboard.set(await this.posService.getDashboard());
    } finally {
      this.loading.set(false);
    }
  }
}
