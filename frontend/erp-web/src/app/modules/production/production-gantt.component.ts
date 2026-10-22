import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { CardComponent } from '../../shared/components/card.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import { IconComponent } from '../../shared/components/icon.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ProductionService, WorkOrder } from './production.service';

interface GanttRow {
  wo: WorkOrder;
  startOffset: number; // days from gantt start
  duration: number;    // days
  overdue: boolean;
}

const STATUS_COLORS: Record<string, string> = {
  Draft: 'bg-neutral-400',
  InProgress: 'bg-blue-500',
  OnHold: 'bg-amber-500',
  Completed: 'bg-green-500',
  Cancelled: 'bg-red-400',
};

@Component({
  selector: 'app-production-gantt',
  standalone: true,
  imports: [DatePipe, DecimalPipe, FormsModule, PageHeaderComponent, CardComponent, ButtonComponent,
    BadgeComponent, SkeletonComponent, InputComponent, IconComponent, EmptyStateComponent],
  template: `
<div class="space-y-6">
  <app-page-header title="Production Schedule" subtitle="Gantt view of all work orders">
    <div class="flex items-center gap-2 flex-wrap">
      <app-input type="date" [ngModel]="viewFrom" (ngModelChange)="viewFrom = $event; buildRows()" />
      <span class="text-fg-muted text-sm">+{{ viewDays }} days</span>
      <app-button variant="ghost" (click)="today()">Today</app-button>
      <div class="flex overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-xs)]">
        <button type="button"
          class="px-3 py-1.5 text-[12px] font-semibold transition-colors"
          [class]="!listView() ? 'bg-primary text-white' : 'text-fg-muted hover:text-fg hover:bg-surface-hover'"
          (click)="listView.set(false)">Gantt</button>
        <div class="w-px bg-border self-stretch"></div>
        <button type="button"
          class="px-3 py-1.5 text-[12px] font-semibold transition-colors"
          [class]="listView() ? 'bg-primary text-white' : 'text-fg-muted hover:text-fg hover:bg-surface-hover'"
          (click)="listView.set(true)">List</button>
      </div>
    </div>
  </app-page-header>

  @if (loading()) {
    <app-skeleton [rows]="6" />
  } @else if (rows().length === 0) {
    <app-empty-state icon="calendar" title="No work orders" body="Create work orders to see them on the Gantt." />
  } @else if (listView()) {

    <!-- ── List view (mobile-friendly) ──────────────────────────────────── -->
    <div class="flex flex-col gap-2">
      @for (row of rows(); track row.wo.id) {
        <div class="rounded-[5px] border border-border bg-surface px-4 py-3.5 shadow-[var(--shadow-card)]">
          <div class="flex items-start justify-between gap-3 flex-wrap">
            <div class="min-w-0">
              <p class="text-[14px] font-semibold text-fg">{{ row.wo.woNumber }}</p>
              <p class="text-[12px] text-fg-muted mt-0.5 truncate">{{ row.wo.productName }}</p>
            </div>
            <div class="flex items-center gap-2 shrink-0 flex-wrap">
              <app-badge [tone]="statusTone(row.wo.status)" size="sm">{{ row.wo.status }}</app-badge>
              @if (row.overdue) {
                <app-badge tone="danger" size="sm">Overdue</app-badge>
              }
            </div>
          </div>
          <div class="mt-2.5 flex items-center gap-2 text-[11.5px] text-fg-muted flex-wrap">
            <span>{{ row.wo.plannedStartDate | date:'d MMM yyyy' }}</span>
            <span>→</span>
            <span>{{ row.wo.plannedEndDate | date:'d MMM yyyy' }}</span>
            <span class="opacity-40">·</span>
            <span>{{ row.duration }} day{{ row.duration === 1 ? '' : 's' }}</span>
          </div>
          <div class="mt-2.5 h-1.5 rounded-full bg-border/50 overflow-hidden">
            <div class="h-full rounded-full transition-all"
                 [class]="barColor(row.wo.status)"
                 [style.width.%]="row.wo.status === 'Completed' ? 100 : row.wo.status === 'InProgress' ? 55 : row.wo.status === 'OnHold' ? 30 : 5">
            </div>
          </div>
        </div>
      }
    </div>

  } @else {

    <!-- ── Gantt view ────────────────────────────────────────────────────── -->
    <app-card>
      <div class="overflow-x-auto">
        <div class="min-w-[900px]">
          <!-- Day header row -->
          <div class="flex border-b border-border text-xs text-fg-muted">
            <div class="w-64 flex-shrink-0 px-4 py-2 font-medium">Work Order</div>
            <div class="flex-1 flex">
              @for (d of dayHeaders(); track d.offset) {
                <div class="flex-1 text-center py-2 border-l border-border/30"
                     [class.font-semibold]="d.isToday"
                     [class.text-primary]="d.isToday">
                  {{ d.label }}
                </div>
              }
            </div>
          </div>

          @for (row of rows(); track row.wo.id) {
            <div class="flex border-b border-border/40 last:border-0 hover:bg-surface-hover group">
              <div class="w-64 flex-shrink-0 px-4 py-3">
                <div class="text-sm font-medium text-fg truncate">{{ row.wo.woNumber }}</div>
                <div class="text-xs text-fg-muted truncate">{{ row.wo.productName }}</div>
                <div class="mt-1">
                  <app-badge [tone]="statusTone(row.wo.status)" size="sm">{{ row.wo.status }}</app-badge>
                  @if (row.overdue) {
                    <app-badge tone="danger" size="sm" class="ml-1">Overdue</app-badge>
                  }
                </div>
              </div>
              <div class="flex-1 relative py-3 flex">
                @for (d of dayHeaders(); track d.offset) {
                  <div [class]="'flex-1 border-l border-border/30' + (d.isToday ? ' bg-primary/5' : '')"></div>
                }
                @if (row.startOffset < viewDays && row.startOffset + row.duration > 0) {
                  <div class="absolute inset-y-3 rounded flex items-center px-2 text-white text-xs font-medium overflow-hidden"
                       [class]="barColor(row.wo.status)"
                       [style.left.%]="Math.max(0, row.startOffset) / viewDays * 100"
                       [style.width.%]="Math.min(row.duration + Math.min(0, row.startOffset), viewDays - Math.max(0, row.startOffset)) / viewDays * 100">
                    <span class="truncate">{{ row.wo.productName }}</span>
                  </div>
                }
              </div>
            </div>
          }
        </div>
      </div>
    </app-card>

    <!-- Legend -->
    <div class="flex flex-wrap gap-4 text-xs text-fg-muted">
      @for (s of statusLegend; track s.label) {
        <div class="flex items-center gap-1.5">
          <div class="h-2.5 w-5 rounded" [class]="s.color"></div>
          <span>{{ s.label }}</span>
        </div>
      }
    </div>

  }
</div>
  `,
})
export class ProductionGanttComponent implements OnInit {
  private readonly service = inject(ProductionService);

  viewFrom = new Date().toISOString().slice(0, 10);
  viewDays = 30;
  loading = signal(true);
  workOrders = signal<WorkOrder[]>([]);
  rows = signal<GanttRow[]>([]);
  listView = signal(false);
  readonly Math = Math;

  readonly statusLegend = [
    { label: 'Draft', color: 'bg-neutral-400' },
    { label: 'In Progress', color: 'bg-blue-500' },
    { label: 'On Hold', color: 'bg-amber-500' },
    { label: 'Completed', color: 'bg-green-500' },
    { label: 'Cancelled', color: 'bg-red-400' },
  ];

  dayHeaders = computed(() => {
    const from = new Date(this.viewFrom + 'T00:00:00');
    const today = new Date(); today.setHours(0, 0, 0, 0);
    return Array.from({ length: this.viewDays }, (_, i) => {
      const d = new Date(from); d.setDate(d.getDate() + i);
      const isToday = d.getTime() === today.getTime();
      const label = i % 7 === 0 || isToday ? `${d.getDate()}/${d.getMonth() + 1}` : '';
      return { offset: i, label, isToday };
    });
  });

  async ngOnInit() {
    this.loading.set(true);
    try {
      const wos = await this.service.getWorkOrders();
      this.workOrders.set(wos);
    } finally {
      this.loading.set(false);
    }
    this.buildRows();
  }

  today() {
    this.viewFrom = new Date().toISOString().slice(0, 10);
    this.buildRows();
  }

  buildRows() {
    const from = new Date(this.viewFrom + 'T00:00:00');
    const now = new Date(); now.setHours(0, 0, 0, 0);
    const rows: GanttRow[] = this.workOrders()
      .filter(w => w.status !== 'Cancelled')
      .map(wo => {
        const start = new Date(wo.plannedStartDate);
        const end = new Date(wo.plannedEndDate);
        const startOffset = Math.round((start.getTime() - from.getTime()) / 86400_000);
        const duration = Math.max(1, Math.round((end.getTime() - start.getTime()) / 86400_000) + 1);
        const overdue = wo.status !== 'Completed' && end < now;
        return { wo, startOffset, duration, overdue };
      })
      .sort((a, b) => a.startOffset - b.startOffset);
    this.rows.set(rows);
  }

  statusTone(status: string): BadgeTone {
    const map: Record<string, BadgeTone> = {
      Draft: 'neutral', InProgress: 'primary', OnHold: 'warning',
      Completed: 'success', Cancelled: 'danger',
    };
    return map[status] ?? 'neutral';
  }

  barColor(status: string): string {
    return STATUS_COLORS[status] ?? 'bg-neutral-400';
  }
}
