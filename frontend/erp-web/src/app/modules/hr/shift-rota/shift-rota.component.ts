import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { WorkSchedule, WorkScheduleService } from '../../organisation/work-schedule/work-schedule.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { Shift, ShiftService } from '../shifts/shift.service';
import { ShiftRotaEntry, ShiftRotaService } from './shift-rota.service';

function isoDate(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

function addDays(date: Date, days: number): Date {
  const d = new Date(date);
  d.setDate(d.getDate() + days);
  return d;
}

function startOfWeek(date: Date): Date {
  const d = new Date(date);
  const day = d.getDay();
  d.setDate(d.getDate() + (day === 0 ? -6 : 1 - day));
  return d;
}

@Component({
  selector: 'app-shift-rota',
  standalone: true,
  imports: [
    FormsModule, RouterLink,
    ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './shift-rota.component.html',
})
export class ShiftRotaComponent implements OnInit {
  private readonly rotaService = inject(ShiftRotaService);
  private readonly employeeService = inject(EmployeeService);
  private readonly shiftService = inject(ShiftService);
  private readonly workScheduleService = inject(WorkScheduleService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  weekStart = signal(startOfWeek(new Date()));

  allEmployees = signal<Employee[]>([]);
  shifts = signal<Shift[]>([]);
  rotaEntries = signal<ShiftRotaEntry[]>([]);
  workSchedule = signal<WorkSchedule>({ workingDays: [1, 2, 3, 4, 5] });

  weekDays = computed(() => Array.from({ length: 7 }, (_, i) => addDays(this.weekStart(), i)));

  weekLabel = computed(() => {
    const days = this.weekDays();
    const from = days[0].toLocaleDateString('en-IN', { month: 'short', day: 'numeric' });
    const to = days[6].toLocaleDateString('en-IN', { month: 'short', day: 'numeric', year: 'numeric' });
    return `${from} – ${to}`;
  });

  // Map "employeeId|dateIso" → entry
  rotaMap = computed(() => {
    const map = new Map<string, ShiftRotaEntry>();
    for (const e of this.rotaEntries()) map.set(`${e.employeeId}|${e.date}`, e);
    return map;
  });

  // Unique employees who have at least one entry this week
  rotaEmployees = computed(() => {
    const ids = new Set(this.rotaEntries().map((e) => e.employeeId));
    return this.allEmployees().filter((e) => ids.has(e.id));
  });

  // Employees not yet in the rota this week (for the add modal)
  availableToAdd = computed(() => {
    const inRota = new Set(this.rotaEmployees().map((e) => e.id));
    return this.allEmployees().filter((e) => !inRota.has(e.id));
  });

  // Add-employee modal
  showAddModal = signal(false);
  selectedEmployeeId = signal('');
  // Per-day shift selection for the new employee row (index 0–6 = Mon–Sun)
  addDayShifts = signal<string[]>([]);
  addSaving = signal(false);

  savingCell = signal<string | null>(null);
  removingId = signal<string | null>(null);
  confirmRemoveEmployee = signal<Employee | null>(null);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [employees, shifts, schedule] = await Promise.all([
        this.employeeService.getAll().catch(() => [] as Employee[]),
        this.shiftService.getAll().catch(() => [] as Shift[]),
        this.workScheduleService.getCached().catch(() => ({ workingDays: [1, 2, 3, 4, 5] } as WorkSchedule)),
      ]);
      this.workSchedule.set(schedule);
      this.allEmployees.set(employees.filter((e) => e.status === 'Active'));
      this.shifts.set(shifts);
      await this.loadWeek();
    } finally {
      this.loading.set(false);
    }
  }

  async prevWeek(): Promise<void> {
    this.weekStart.set(addDays(this.weekStart(), -7));
    await this.loadWeek();
  }

  async nextWeek(): Promise<void> {
    this.weekStart.set(addDays(this.weekStart(), 7));
    await this.loadWeek();
  }

  async goToday(): Promise<void> {
    this.weekStart.set(startOfWeek(new Date()));
    await this.loadWeek();
  }

  private async loadWeek(): Promise<void> {
    const days = this.weekDays();
    const entries = await this.rotaService
      .getByDateRange(isoDate(days[0]), isoDate(days[6]))
      .catch(() => [] as ShiftRotaEntry[]);
    this.rotaEntries.set(entries);
  }

  openAddModal(): void {
    const dayShiftId = this.shifts()[0]?.id ?? '';
    this.selectedEmployeeId.set('');
    this.addDayShifts.set(Array(7).fill(dayShiftId));
    this.showAddModal.set(true);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  async confirmAdd(): Promise<void> {
    const employeeId = this.selectedEmployeeId();
    if (!employeeId) return;
    const days = this.weekDays();
    const dayShifts = this.addDayShifts();
    this.addSaving.set(true);
    try {
      const results = await Promise.all(
        days.map((day, i) => {
          const shiftId = dayShifts[i];
          if (!shiftId) return Promise.resolve(null);
          return this.rotaService.upsert(employeeId, shiftId, isoDate(day));
        }),
      );
      const employee = this.allEmployees().find((e) => e.id === employeeId)!;
      const newEntries: ShiftRotaEntry[] = [];
      days.forEach((day, i) => {
        const shiftId = dayShifts[i];
        const id = results[i];
        if (!shiftId || !id) return;
        const shift = this.shifts().find((s) => s.id === shiftId)!;
        newEntries.push({
          id,
          employeeId,
          employeeName: `${employee.firstName} ${employee.lastName}`,
          shiftId,
          shiftName: shift.name,
          shiftStartTime: shift.startTime,
          shiftEndTime: shift.endTime,
          date: isoDate(day),
        });
      });
      this.rotaEntries.update((list) => [...list, ...newEntries]);
      this.closeAddModal();
      this.toast.success(`${employee.firstName} ${employee.lastName} added to the rota.`);
    } catch {
      this.toast.error('Could not save the rota entries.');
    } finally {
      this.addSaving.set(false);
    }
  }

  promptRemove(employee: Employee): void {
    this.confirmRemoveEmployee.set(employee);
  }

  cancelRemove(): void {
    this.confirmRemoveEmployee.set(null);
  }

  async removeEmployee(employee: Employee): Promise<void> {
    this.confirmRemoveEmployee.set(null);
    this.removingId.set(employee.id);
    const days = this.weekDays();
    try {
      const toDelete = days
        .map((d) => this.rotaMap().get(`${employee.id}|${isoDate(d)}`))
        .filter((e): e is ShiftRotaEntry => !!e);
      await Promise.all(toDelete.map((e) => this.rotaService.delete(e.id)));
      this.rotaEntries.update((list) => list.filter((e) => e.employeeId !== employee.id));
      this.toast.success(`${employee.firstName} removed from this week's rota.`);
    } catch {
      this.toast.error('Could not remove from rota.');
    } finally {
      this.removingId.set(null);
    }
  }

  async onShiftChange(employeeId: string, date: Date, shiftId: string): Promise<void> {
    const dateStr = isoDate(date);
    const key = `${employeeId}|${dateStr}`;
    this.savingCell.set(key);
    try {
      const existing = this.rotaMap().get(key);
      if (!shiftId) {
        if (existing) {
          await this.rotaService.delete(existing.id);
          this.rotaEntries.update((list) => list.filter((e) => e.id !== existing.id));
        }
        return;
      }
      const id = await this.rotaService.upsert(employeeId, shiftId, dateStr);
      const shift = this.shifts().find((s) => s.id === shiftId)!;
      const employee = this.allEmployees().find((e) => e.id === employeeId)!;
      const newEntry: ShiftRotaEntry = {
        id,
        employeeId,
        employeeName: `${employee.firstName} ${employee.lastName}`,
        shiftId,
        shiftName: shift.name,
        shiftStartTime: shift.startTime,
        shiftEndTime: shift.endTime,
        date: dateStr,
      };
      this.rotaEntries.update((list) => {
        const without = list.filter((e) => !(e.employeeId === employeeId && e.date === dateStr));
        return [...without, newEntry];
      });
    } catch {
      this.toast.error('Could not save the shift assignment.');
    } finally {
      this.savingCell.set(null);
    }
  }

  getShiftId(employeeId: string, date: Date): string {
    return this.rotaMap().get(`${employeeId}|${isoDate(date)}`)?.shiftId ?? '';
  }

  dayLabel(date: Date): string {
    return date.toLocaleDateString('en-IN', { weekday: 'short', day: 'numeric' });
  }

  isToday(date: Date): boolean {
    return isoDate(date) === isoDate(new Date());
  }

  isWorkingDay(date: Date): boolean {
    return this.workSchedule().workingDays.includes(date.getDay());
  }

  setAddDayShift(index: number, shiftId: string): void {
    this.addDayShifts.update((arr) => {
      const copy = [...arr];
      copy[index] = shiftId;
      return copy;
    });
  }

  isoDate = isoDate;
}
