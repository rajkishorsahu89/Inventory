import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { WorkScheduleService } from './work-schedule.service';

const DAY_NAMES = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
const DAY_SHORT = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

@Component({
  selector: 'app-work-schedule',
  standalone: true,
  imports: [ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './work-schedule.component.html',
})
export class WorkScheduleComponent implements OnInit {
  private readonly service = inject(WorkScheduleService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);

  // Selected working days (set of DayOfWeek ints)
  selected = signal<Set<number>>(new Set([1, 2, 3, 4, 5]));

  readonly days = [1, 2, 3, 4, 5, 6, 0]; // Mon-first display order
  readonly dayNames = DAY_NAMES;
  readonly dayShort = DAY_SHORT;

  workingDayCount = computed(() => this.selected().size);

  async ngOnInit(): Promise<void> {
    try {
      const s = await this.service.get();
      this.selected.set(new Set(s.workingDays));
    } finally {
      this.loading.set(false);
    }
  }

  toggle(day: number): void {
    this.selected.update((s) => {
      const next = new Set(s);
      if (next.has(day)) {
        if (next.size === 1) return s; // must keep at least one
        next.delete(day);
      } else {
        next.add(day);
      }
      return next;
    });
  }

  isSelected(day: number): boolean {
    return this.selected().has(day);
  }

  applyPreset(preset: '5' | '6'): void {
    this.selected.set(preset === '5' ? new Set([1, 2, 3, 4, 5]) : new Set([1, 2, 3, 4, 5, 6]));
  }

  async save(): Promise<void> {
    this.saving.set(true);
    try {
      await this.service.update({ workingDays: Array.from(this.selected()) });
      this.service.invalidateCache();
      this.toast.success('Work schedule saved.');
    } catch {
      this.toast.error('Could not save — please try again.');
    } finally {
      this.saving.set(false);
    }
  }
}
