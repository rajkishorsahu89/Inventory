import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { InputComponent } from '../../shared/components/input.component';
import { Employee } from '../hr/employees/employee.service';
import { AttendanceRecord, EssService, LeaveRequest } from './ess.service';

const LEAVE_STATUS_TONE: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-my-workspace',
  standalone: true,
  imports: [FormsModule, RouterLink, DatePipe, CardComponent, ButtonComponent, InputComponent, BadgeComponent],
  templateUrl: './my-workspace.component.html',
})
export class MyWorkspaceComponent implements OnInit {
  private readonly ess = inject(EssService);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  attendance = signal<AttendanceRecord[]>([]);
  leave = signal<LeaveRequest[]>([]);
  attendanceBusy = signal(false);
  leaveSubmitting = signal(false);
  leaveError = signal('');

  todayRecord = computed(() => this.attendance().find((a) => a.date === todayIso()) ?? null);

  leaveForm = { leaveType: 'Casual', startDate: '', endDate: '', reason: '' };

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
      await this.refreshAttendance();
      await this.refreshLeave();
    } catch {
      this.profile.set(null);
    } finally {
      this.loading.set(false);
    }
  }

  private async refreshAttendance(): Promise<void> {
    this.attendance.set(await this.ess.getMyAttendance());
  }

  private async refreshLeave(): Promise<void> {
    this.leave.set(await this.ess.getMyLeave());
  }

  async checkIn(): Promise<void> {
    this.attendanceBusy.set(true);
    try {
      await this.ess.checkIn();
      await this.refreshAttendance();
    } finally {
      this.attendanceBusy.set(false);
    }
  }

  async checkOut(): Promise<void> {
    this.attendanceBusy.set(true);
    try {
      await this.ess.checkOut();
      await this.refreshAttendance();
    } finally {
      this.attendanceBusy.set(false);
    }
  }

  async submitLeave(): Promise<void> {
    this.leaveError.set('');
    if (!this.leaveForm.startDate || !this.leaveForm.endDate || !this.leaveForm.reason.trim()) {
      this.leaveError.set('Fill in start date, end date, and a reason.');
      return;
    }

    this.leaveSubmitting.set(true);
    try {
      await this.ess.requestLeave(this.leaveForm);
      this.leaveForm = { leaveType: 'Casual', startDate: '', endDate: '', reason: '' };
      await this.refreshLeave();
    } catch {
      this.leaveError.set('Could not submit that leave request.');
    } finally {
      this.leaveSubmitting.set(false);
    }
  }

  async cancelLeave(item: LeaveRequest): Promise<void> {
    await this.ess.cancelLeave(item.id);
    await this.refreshLeave();
  }

  statusTone(status: string): BadgeTone {
    return LEAVE_STATUS_TONE[status] ?? 'neutral';
  }
}
