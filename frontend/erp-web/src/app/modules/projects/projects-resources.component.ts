import { DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { MemberUtilisation, ProjectService, ResourceUtilisation } from './project.service';

@Component({
  selector: 'app-projects-resources',
  standalone: true,
  imports: [DecimalPipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  template: `
<div class="space-y-6">
  <app-page-header title="Resource Utilisation" subtitle="Hours logged per person across all projects.">
    <div class="flex gap-2 items-center">
      <input type="date" [(ngModel)]="from" class="rounded-[5px] border border-border bg-surface px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none" />
      <span class="text-fg-muted text-[12px]">to</span>
      <input type="date" [(ngModel)]="to" class="rounded-[5px] border border-border bg-surface px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none" />
      <app-button variant="secondary" (click)="load()" [loading]="loading()">
        <app-icon name="refresh" [size]="3.5" />
        Refresh
      </app-button>
    </div>
  </app-page-header>

  @if (loading()) {
    <app-card><div class="p-5"><app-skeleton [rows]="6" /></div></app-card>
  } @else if (data()?.members?.length === 0) {
    <app-empty-state icon="clock" title="No time entries" description="No time logged in the selected period." />
  } @else {
    <!-- Summary strip -->
    <div class="grid grid-cols-2 gap-4 sm:grid-cols-4">
      <app-card>
        <div class="p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wide text-fg-muted">People</p>
          <p class="mt-1 text-[26px] font-bold text-fg font-mono">{{ data()?.members?.length ?? 0 }}</p>
        </div>
      </app-card>
      <app-card>
        <div class="p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Total Hours</p>
          <p class="mt-1 text-[26px] font-bold text-fg font-mono">{{ totalHours() | number:'1.1-1' }}</p>
        </div>
      </app-card>
      <app-card>
        <div class="p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Billable Hours</p>
          <p class="mt-1 text-[26px] font-bold text-primary font-mono">{{ totalBillable() | number:'1.1-1' }}</p>
        </div>
      </app-card>
      <app-card>
        <div class="p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Billable %</p>
          <p class="mt-1 text-[26px] font-bold text-fg font-mono">{{ billablePct() | number:'1.0-0' }}%</p>
        </div>
      </app-card>
    </div>

    <!-- Per-member rows -->
    <app-card>
      <div class="divide-y divide-border">
        @for (m of data()!.members; track m.employeeName) {
          <div class="p-4">
            <div class="flex items-center justify-between gap-4 mb-3">
              <div class="flex items-center gap-3 min-w-0">
                <div class="size-8 rounded-full bg-primary/10 flex items-center justify-center text-[13px] font-semibold text-primary flex-shrink-0">
                  {{ m.employeeName[0]?.toUpperCase() }}
                </div>
                <span class="text-[13px] font-semibold text-fg truncate">{{ m.employeeName }}</span>
              </div>
              <div class="flex gap-4 text-[12px] text-fg-muted flex-shrink-0">
                <span>{{ m.totalHours | number:'1.1-1' }}h total</span>
                <span class="text-primary">{{ m.billableHours | number:'1.1-1' }}h billable</span>
              </div>
            </div>
            <!-- Bar chart per project -->
            <div class="space-y-1.5">
              @for (p of m.byProject; track p.projectId) {
                <div class="flex items-center gap-3">
                  <span class="w-40 truncate text-[11px] text-fg-muted flex-shrink-0">{{ p.projectName }}</span>
                  <div class="flex-1 h-2 rounded-full bg-border overflow-hidden">
                    <div class="h-full rounded-full bg-primary/60"
                      [style.width.%]="m.totalHours > 0 ? (p.hours / m.totalHours * 100) : 0"></div>
                  </div>
                  <span class="w-14 text-right text-[11px] font-medium text-fg flex-shrink-0">{{ p.hours | number:'1.1-1' }}h</span>
                </div>
              }
            </div>
          </div>
        }
      </div>
    </app-card>
  }
</div>
`,
})
export class ProjectsResourcesComponent implements OnInit {
  private readonly service = inject(ProjectService);

  loading = signal(true);
  data = signal<ResourceUtilisation | null>(null);

  from = this.defaultFrom();
  to = this.defaultTo();

  totalHours = computed(() => this.data()?.members.reduce((s, m) => s + m.totalHours, 0) ?? 0);
  totalBillable = computed(() => this.data()?.members.reduce((s, m) => s + m.billableHours, 0) ?? 0);
  billablePct = computed(() => this.totalHours() > 0 ? this.totalBillable() / this.totalHours() * 100 : 0);

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try {
      this.data.set(await this.service.getResourceUtilisation(this.from, this.to));
    } finally {
      this.loading.set(false);
    }
  }

  private defaultFrom(): string {
    const d = new Date(); d.setDate(d.getDate() - 30);
    return d.toISOString().slice(0, 10);
  }
  private defaultTo(): string { return new Date().toISOString().slice(0, 10); }
}
