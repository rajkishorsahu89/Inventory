import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MaintenanceService, MaintenanceSchedule, MaintenanceWorkOrder } from './maintenance.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';

interface CalendarDay {
  date: Date;
  isCurrentMonth: boolean;
  isToday: boolean;
  schedules: MaintenanceSchedule[];
  workOrders: MaintenanceWorkOrder[];
}

@Component({
  selector: 'app-maintenance-calendar',
  standalone: true,
  imports: [CommonModule, DatePipe, RouterLink, PageHeaderComponent, ButtonComponent, CardComponent, IconComponent, SkeletonComponent],
  templateUrl: './maintenance-calendar.component.html',
})
export class MaintenanceCalendarComponent implements OnInit {
  private svc = inject(MaintenanceService);

  loading = signal(true);
  private schedules = signal<MaintenanceSchedule[]>([]);
  private workOrders = signal<MaintenanceWorkOrder[]>([]);

  viewYear = signal(new Date().getFullYear());
  viewMonth = signal(new Date().getMonth()); // 0-indexed

  readonly monthLabel = computed(() =>
    new Date(this.viewYear(), this.viewMonth(), 1).toLocaleDateString('en-US', { month: 'long', year: 'numeric' })
  );

  readonly days = computed<CalendarDay[]>(() => {
    const year = this.viewYear();
    const month = this.viewMonth();
    const today = new Date();
    const todayStr = today.toISOString().slice(0, 10);

    const firstDay = new Date(year, month, 1);
    const lastDay = new Date(year, month + 1, 0);
    const startDow = firstDay.getDay(); // 0=Sun

    const days: CalendarDay[] = [];

    // Pad start from previous month
    for (let i = startDow - 1; i >= 0; i--) {
      const d = new Date(year, month, -i);
      days.push({ date: d, isCurrentMonth: false, isToday: false, schedules: [], workOrders: [] });
    }

    for (let d = 1; d <= lastDay.getDate(); d++) {
      const date = new Date(year, month, d);
      const ds = date.toISOString().slice(0, 10);
      days.push({
        date,
        isCurrentMonth: true,
        isToday: ds === todayStr,
        schedules: this.schedules().filter(s => s.nextDueDate.slice(0, 10) === ds),
        workOrders: this.workOrders().filter(w => w.status !== 'Completed' && w.status !== 'Cancelled' && w.dueDate.slice(0, 10) === ds),
      });
    }

    // Pad end to fill grid (always show 6 rows = 42 cells)
    while (days.length < 42) {
      const d = new Date(year, month + 1, days.length - lastDay.getDate() - startDow + 1);
      days.push({ date: d, isCurrentMonth: false, isToday: false, schedules: [], workOrders: [] });
    }

    return days;
  });

  readonly weekDays = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

  async ngOnInit() {
    try {
      const [s, w] = await Promise.all([this.svc.getSchedules(), this.svc.getWorkOrders()]);
      this.schedules.set(s);
      this.workOrders.set(w);
    } finally { this.loading.set(false); }
  }

  prevMonth() {
    if (this.viewMonth() === 0) { this.viewMonth.set(11); this.viewYear.update(y => y - 1); }
    else { this.viewMonth.update(m => m - 1); }
  }

  nextMonth() {
    if (this.viewMonth() === 11) { this.viewMonth.set(0); this.viewYear.update(y => y + 1); }
    else { this.viewMonth.update(m => m + 1); }
  }

  today() { this.viewYear.set(new Date().getFullYear()); this.viewMonth.set(new Date().getMonth()); }

  priorityColor(p: string): string {
    if (p === 'Critical') return 'bg-danger text-white';
    if (p === 'High') return 'bg-warning text-white';
    return 'bg-primary text-white';
  }
}
