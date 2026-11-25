import { Component, OnInit, inject, signal } from '@angular/core';
import { ProductionService, WorkCenterUtilisation } from './production.service';
import { ToastService } from '../../core/toast/toast.service';
import { DecimalPipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';

@Component({
  selector: 'app-production-capacity',
  standalone: true,
  imports: [DecimalPipe, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, IconComponent, BadgeComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Capacity Planning" subtitle="Work center utilisation and machine scheduling overview.">
        <app-button variant="secondary" (click)="load()" [loading]="loading()">
          <app-icon name="refresh" [size]="3.5" /> Refresh
        </app-button>
      </app-page-header>

      @if (loading()) {
        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          @for (_ of [1,2,3]; track $index) {
            <app-skeleton height="140px" />
          }
        </div>
      } @else if (utilisation().length === 0) {
        <div class="flex flex-col items-center justify-center py-20 text-center">
          <app-icon name="bar-chart" [size]="12" class="mb-4 text-fg-muted" />
          <p class="text-[14px] font-medium text-fg">No capacity data</p>
          <p class="mt-1 text-[12px] text-fg-muted">Add work centers and assign operations to work orders to see utilisation.</p>
        </div>
      } @else {
        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          @for (wc of utilisation(); track wc.workCenterId) {
            <app-card class="p-5">
              <div class="flex items-start justify-between mb-3">
                <div>
                  <p class="text-[14px] font-semibold text-fg">{{ wc.workCenterName }}</p>
                  <p class="text-[11px] text-fg-muted mt-0.5">Capacity: {{ wc.capacity }} unit/hr</p>
                </div>
                <app-badge [tone]="utilisationTone(wc.utilisationPct)">{{ wc.utilisationPct }}%</app-badge>
              </div>

              <!-- Progress bar -->
              <div class="mb-3">
                <div class="flex justify-between text-[11px] text-fg-muted mb-1">
                  <span>Utilisation</span>
                  <span>{{ wc.utilisationPct }}%</span>
                </div>
                <div class="h-2 w-full rounded-full bg-border overflow-hidden">
                  <div class="h-2 rounded-full transition-all duration-500"
                    [class]="utilisationBarClass(wc.utilisationPct)"
                    [style.width.%]="Math.min(wc.utilisationPct, 100)"></div>
                </div>
              </div>

              <div class="grid grid-cols-2 gap-3 text-[12px]">
                <div>
                  <p class="text-fg-muted text-[10px] uppercase tracking-[.7px] font-semibold mb-0.5">Planned Hrs</p>
                  <p class="font-semibold text-fg tabular-nums">{{ wc.plannedHrs | number:'1.1-1' }}</p>
                </div>
                <div>
                  <p class="text-fg-muted text-[10px] uppercase tracking-[.7px] font-semibold mb-0.5">Actual Hrs</p>
                  <p class="font-semibold text-fg tabular-nums">{{ wc.actualHrs | number:'1.1-1' }}</p>
                </div>
              </div>
            </app-card>
          }
        </div>

        <!-- Summary table -->
        <app-card>
          <div class="px-5 py-3 border-b border-border">
            <h2 class="text-[13px] font-semibold text-fg">All Work Centers</h2>
          </div>
          <div class="overflow-x-auto">
            <table class="app-table">
              <thead>
                <tr>
                  <th>Work Center</th>
                  <th class="text-right">Capacity</th>
                  <th class="text-right">Planned Hrs</th>
                  <th class="text-right">Actual Hrs</th>
                  <th class="text-right">Utilisation</th>
                </tr>
              </thead>
              <tbody>
                @for (wc of utilisation(); track wc.workCenterId) {
                  <tr>
                    <td class="font-medium text-fg">{{ wc.workCenterName }}</td>
                    <td class="text-right tabular-nums">{{ wc.capacity }}</td>
                    <td class="text-right tabular-nums">{{ wc.plannedHrs | number:'1.1-1' }}</td>
                    <td class="text-right tabular-nums">{{ wc.actualHrs | number:'1.1-1' }}</td>
                    <td class="text-right">
                      <app-badge [tone]="utilisationTone(wc.utilisationPct)">{{ wc.utilisationPct }}%</app-badge>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </app-card>
      }
    </div>
  `,
})
export class ProductionCapacityComponent implements OnInit {
  private svc = inject(ProductionService);
  private toast = inject(ToastService);

  utilisation = signal<WorkCenterUtilisation[]>([]);
  loading = signal(true);

  readonly Math = Math;

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try { this.utilisation.set(await this.svc.getCapacityReport()); }
    catch { this.toast.error('Failed to load capacity report.'); }
    finally { this.loading.set(false); }
  }

  utilisationTone(pct: number): BadgeTone {
    if (pct >= 90) return 'danger';
    if (pct >= 70) return 'warning';
    if (pct > 0) return 'success';
    return 'neutral';
  }

  utilisationBarClass(pct: number): string {
    if (pct >= 90) return 'bg-danger';
    if (pct >= 70) return 'bg-warning';
    if (pct > 0) return 'bg-success';
    return 'bg-fg-muted';
  }
}
