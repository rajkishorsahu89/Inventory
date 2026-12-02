import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ProficiencyMeterComponent } from '../../shared/components/proficiency-meter.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TabItem, TabsComponent } from '../../shared/components/tabs.component';
import { HumanizeStatusPipe } from '../../shared/pipes/humanize-status.pipe';
import { exportToCsv } from '../../shared/utils/csv-export';
import { ToastService } from '../../core/toast/toast.service';
import { AppNotification, NotificationService } from '../../core/notifications/notification.service';
import { UserPermissionsStore } from '../../core/auth/user-permissions.store';
import { WorkSchedule, WorkScheduleService } from '../organisation/work-schedule/work-schedule.service';
import { Announcement, AnnouncementService } from '../../core/announcements/announcement.service';
import { Asset } from '../hr/assets/asset.service';
import { Employee } from '../hr/employees/employee.service';
import { LeavePolicyService } from '../hr/leave/leave-policy.service';
import { Certification, EmployeeSkill, Skill, SkillService } from '../hr/skills/skill.service';
import { Survey } from '../hr/surveys/survey.service';
import { AttendanceRecord, EssService, Goal, LeaveBalance, LeaveRequest, Payslip, PayslipSummary, Review } from './ess.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

const LEAVE_STATUS_TONE: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

// Local calendar components, not `toISOString().slice(0, 10)` — that
// round-trips through UTC and silently shifts the date back a day for
// anyone in a positive UTC-offset timezone (e.g. IST) between midnight and
// their offset amount past midnight. See attendance-admin.component.ts's
// toIso for the fuller writeup of this bug.
function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

interface AttendanceCalendarDay {
  date: Date;
  inMonth: boolean;
  isToday: boolean;
  isFuture: boolean;
  record: AttendanceRecord | null;
}

function toDateOnly(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate());
}

function isSameDate(a: Date, b: Date): boolean {
  return a.getTime() === b.getTime();
}

// Same reasoning as leave-admin.component.ts's parseDateOnly / holidays.component.ts's
// parseDateOnly — an attendance date is a pure calendar date, never round-tripped
// through Date's UTC-based string parsing.
function parseDateOnly(value: string): Date {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(year, month - 1, day);
}

const WEEKDAY_LABELS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

interface MonthlyLeaveBar {
  label: string;
  value: number;
  pct: number;
}

@Component({
  selector: 'app-my-workspace',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    CurrencyPipe,
    DatePipe,
    CardComponent,
    ButtonComponent,
    InputComponent,
    BadgeComponent,
    EmptyStateComponent,
    HumanizeStatusPipe,
    IconComponent,
    PageHeaderComponent,
    ProficiencyMeterComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
    TabsComponent,
    OrgCurrencyPipe],
  templateUrl: './my-workspace.component.html',
})
export class MyWorkspaceComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly notificationService = inject(NotificationService);
  private readonly skillService = inject(SkillService);
  private readonly leavePolicyService = inject(LeavePolicyService);
  private readonly workScheduleService = inject(WorkScheduleService);
  private readonly announcementService = inject(AnnouncementService);
  private workSchedule = signal<WorkSchedule | null>(null);
  private readonly toast = inject(ToastService);
  readonly userPermissions = inject(UserPermissionsStore);
  private readonly route = inject(ActivatedRoute);
  leaveTypeOptions = signal<SelectOption[]>([]);

  // Defaults to Leave, but a link can deep-link to any tab via ?tab=... —
  // used by the "New survey to complete" notification's link.
  activeTab = signal(this.route.snapshot.queryParamMap.get('tab') ?? 'leave');

  tabs = computed<TabItem[]>(() => {
    const items: TabItem[] = [{ id: 'leave', label: 'Leave', icon: 'calendar' }];
    if (this.payslipsAvailable()) {
      items.push({ id: 'payslips', label: 'Payslips', icon: 'banknote' });
    }
    items.push({ id: 'goals', label: 'Goals & reviews', icon: 'target' });
    items.push({ id: 'skills', label: 'Skills & certs', icon: 'star', count: this.skills().length + this.certifications().length });
    if (this.assets().length > 0) {
      items.push({ id: 'assets', label: 'Assets', icon: 'briefcase', count: this.assets().length });
    }
    if (this.surveys().length > 0) {
      items.push({ id: 'surveys', label: 'Surveys', icon: 'alert-circle', count: this.surveys().length });
    }
    return items;
  });

  loading = signal(true);
  profile = signal<Employee | null>(null);
  editingContactDetails = signal(false);
  savingContactDetails = signal(false);
  contactDetailsForm = {
    personalPhone: '',
    personalEmail: '',
    address: '',
    emergencyContactName: '',
    emergencyContactRelationship: '',
    emergencyContactPhone: '',
  };
  attendance = signal<AttendanceRecord[]>([]);
  leave = signal<LeaveRequest[]>([]);
  balance = signal<LeaveBalance[]>([]);
  attendanceBusy = signal(false);
  leaveSubmitting = signal(false);
  leaveError = signal('');
  showLeaveModal = signal(false);
  cancelLeaveTarget = signal<LeaveRequest | null>(null);

  // Payslips depend on the Payroll module being active for this org — fetched
  // separately from the rest of ESS (own try/catch) so an org without Payroll
  // still gets a working workspace instead of the whole page failing to load.
  payslipsAvailable = signal(true);
  payslips = signal<PayslipSummary[]>([]);
  expandedPayslipId = signal<string | null>(null);
  payslipDetails = signal<Record<string, Payslip>>({});
  loadingPayslipDetail = signal<string | null>(null);
  downloadingPayslipId = signal<string | null>(null);

  goals = signal<Goal[]>([]);
  addingGoal = signal(false);
  savingGoal = signal(false);
  goalForm = { title: '', description: '', dueDate: '' };
  updatingGoalId = signal<string | null>(null);

  reviews = signal<Review[]>([]);
  acknowledgingReviewId = signal<string | null>(null);
  submittingSelfAssessmentId = signal<string | null>(null);
  employeeCommentsDraft: Record<string, string> = {};
  selfAssessmentDraft: Record<string, { rating: number | null; comments: string }> = {};
  selectedReview = signal<Review | null>(null);

  assets = signal<Asset[]>([]);
  acknowledgingAssetId = signal<string | null>(null);

  skills = signal<EmployeeSkill[]>([]);
  masterSkills = signal<Skill[]>([]);
  addingSkill = signal(false);
  savingSkill = signal(false);
  deletingSkillId = signal<string | null>(null);
  confirmDeleteSkill = signal<EmployeeSkill | null>(null);
  confirmDeleteCertification = signal<Certification | null>(null);
  skillForm = { skillId: '', customSkillName: '', proficiency: 'Intermediate' };
  skillInputMode = signal<'pick' | 'custom'>('pick');

  masterSkillOptions = computed<SelectOption[]>(() =>
    this.masterSkills().map((s) => ({ value: s.id, label: s.name })),
  );

  readonly PROFICIENCY_OPTIONS: SelectOption[] = [
    { value: 'Beginner', label: 'Beginner' },
    { value: 'Intermediate', label: 'Intermediate' },
    { value: 'Advanced', label: 'Advanced' },
    { value: 'Expert', label: 'Expert' },
  ];

  certifications = signal<Certification[]>([]);
  addingCertification = signal(false);
  savingCertification = signal(false);
  certificationForm = { name: '', issuingOrganization: '', issuedOn: '', expiresOn: '' };
  deletingCertificationId = signal<string | null>(null);

  announcements = signal<Announcement[]>([]);

  surveys = signal<Survey[]>([]);
  recentNotifications = signal<AppNotification[]>([]);
  surveysAvailable = signal(true);
  respondingSurveyId = signal<string | null>(null);
  submittingSurveyId = signal<string | null>(null);
  // For multi-question surveys: answers keyed by questionId; for legacy: { score, comment }
  surveyResponseForm: Record<string, { answers: Record<string, number | null>; score: number | null; comment: string }> = {};
  readonly defaultSurveyQuestion = 'How likely are you to recommend this workplace to a friend? (0 = not likely, 10 = extremely likely)';

  todayRecord = computed(() => this.attendance().find((a) => a.date === todayIso()) ?? null);

  readonly weekdayLabels = WEEKDAY_LABELS;
  attendanceMonth = signal(toDateOnly(new Date()));

  attendanceMonthLabel = computed(() => this.attendanceMonth().toLocaleString('default', { month: 'long', year: 'numeric' }));

  attendanceCalendarWeeks = computed<AttendanceCalendarDay[][]>(() => {
    const month = this.attendanceMonth();
    const today = toDateOnly(new Date());
    const firstOfMonth = new Date(month.getFullYear(), month.getMonth(), 1);
    const gridStart = new Date(firstOfMonth);
    gridStart.setDate(gridStart.getDate() - firstOfMonth.getDay());

    const records = this.attendance();

    const days: AttendanceCalendarDay[] = [];
    for (let i = 0; i < 42; i++) {
      const date = new Date(gridStart);
      date.setDate(gridStart.getDate() + i);
      const record = records.find((r) => isSameDate(parseDateOnly(r.date), date)) ?? null;
      days.push({
        date,
        inMonth: date.getMonth() === month.getMonth(),
        isToday: isSameDate(date, today),
        isFuture: date > today,
        record,
      });
    }

    const weeks: AttendanceCalendarDay[][] = [];
    for (let i = 0; i < days.length; i += 7) weeks.push(days.slice(i, i + 7));
    return weeks;
  });

  // Present-day count for the visible month only, not the whole fetched history —
  // matches what the calendar grid actually shows.
  presentDaysThisView = computed(
    () => this.attendance().filter((r) => parseDateOnly(r.date).getMonth() === this.attendanceMonth().getMonth()
      && parseDateOnly(r.date).getFullYear() === this.attendanceMonth().getFullYear()).length,
  );

  attendanceViewMode = signal<'calendar' | 'list'>('calendar');

  attendanceListForMonth = computed(() => {
    const month = this.attendanceMonth();
    return this.attendance()
      .filter((r) => {
        const d = parseDateOnly(r.date);
        return d.getMonth() === month.getMonth() && d.getFullYear() === month.getFullYear();
      })
      .slice()
      .sort((a, b) => b.date.localeCompare(a.date));
  });

  attendanceDuration(record: AttendanceRecord): string {
    if (!record.checkOutAt) return 'Still in';
    const totalMinutes = Math.max(0, Math.round((new Date(record.checkOutAt).getTime() - new Date(record.checkInAt).getTime()) / 60_000));
    return `${Math.floor(totalMinutes / 60)}h ${totalMinutes % 60}m`;
  }

  // Average time-of-day (not average duration) across the visible month's
  // records — averaging clock times, not elapsed time, is what "usually
  // clocks in around 9:15" means.
  private averageTimeOfDay(times: string[]): string {
    if (times.length === 0) return '—';
    const avgMinutes = Math.round(
      times.reduce((sum, iso) => {
        const d = new Date(iso);
        return sum + d.getHours() * 60 + d.getMinutes();
      }, 0) / times.length,
    );
    const hours24 = Math.floor(avgMinutes / 60) % 24;
    const minutes = avgMinutes % 60;
    const period = hours24 >= 12 ? 'PM' : 'AM';
    const hours12 = hours24 % 12 === 0 ? 12 : hours24 % 12;
    return `${hours12}:${String(minutes).padStart(2, '0')} ${period}`;
  }

  avgClockIn = computed(() => this.averageTimeOfDay(this.attendanceListForMonth().map((r) => r.checkInAt)));
  avgClockOut = computed(() =>
    this.averageTimeOfDay(
      this.attendanceListForMonth()
        .map((r) => r.checkOutAt)
        .filter((v): v is string => v !== null),
    ),
  );

  private timeStringToMinutes(time: string): number {
    const [h, m] = time.split(':').map(Number);
    return h * 60 + m;
  }

  // null (shown as "—") when the employee has no shift assigned — there's no
  // standard-hours figure to measure overtime against, and a fabricated
  // default (e.g. "assume 8h") would misreport it rather than admit it's
  // unknown.
  overtimeMinutesThisView = computed<number | null>(() => {
    const profile = this.profile();
    if (!profile?.shiftStartTime || !profile?.shiftEndTime) return null;

    const standardMinutes = this.timeStringToMinutes(profile.shiftEndTime) - this.timeStringToMinutes(profile.shiftStartTime);
    if (standardMinutes <= 0) return null;

    return this.attendanceListForMonth()
      .filter((r) => r.checkOutAt)
      .reduce((sum, r) => {
        const workedMinutes = Math.round((new Date(r.checkOutAt!).getTime() - new Date(r.checkInAt).getTime()) / 60_000);
        return sum + Math.max(0, workedMinutes - standardMinutes);
      }, 0);
  });

  overtimeLabel = computed(() => {
    const minutes = this.overtimeMinutesThisView();
    if (minutes === null) return '—';
    if (minutes < 60) return `${minutes}m`;
    return `${Math.floor(minutes / 60)}h ${minutes % 60}m`;
  });

  downloadAttendanceReport(): void {
    const rows = this.attendanceListForMonth().map((r) => ({
      Date: r.date,
      'Check in': r.checkInAt,
      'Check out': r.checkOutAt ?? '',
      Duration: this.attendanceDuration(r),
      Source: r.source,
    }));
    exportToCsv(`my-attendance-${this.attendanceMonth().getFullYear()}-${String(this.attendanceMonth().getMonth() + 1).padStart(2, '0')}.csv`, rows);
  }

  // Not the `date` pipe — record.date is a bare "YYYY-MM-DD" with no time
  // component, and Angular's DatePipe parses that as UTC midnight, which can
  // read back as the previous day in a timezone behind UTC.
  attendanceDateLabel(dateStr: string): string {
    return parseDateOnly(dateStr).toLocaleDateString(undefined, { weekday: 'short', month: 'short', day: 'numeric' });
  }

  changeAttendanceMonth(delta: number): void {
    const month = this.attendanceMonth();
    this.attendanceMonth.set(toDateOnly(new Date(month.getFullYear(), month.getMonth() + delta, 1)));
  }

  goToCurrentAttendanceMonth(): void {
    this.attendanceMonth.set(toDateOnly(new Date(new Date().getFullYear(), new Date().getMonth(), 1)));
  }

  leaveForm = { leaveType: 'Casual', startDate: '', endDate: '', reason: '' };
  readonly currentYear = new Date().getFullYear();

  // Plain methods, not computed() — leaveForm is a template-bound plain
  // object (not a signal), so these just re-run on Angular's own change
  // detection, same as leaveDaysCount below.
  selectedBalance(): LeaveBalance | null {
    return this.balance().find((b) => b.leaveType === this.leaveForm.leaveType) ?? null;
  }

  requestedDays(): number {
    if (!this.leaveForm.startDate || !this.leaveForm.endDate) return 0;
    const start = parseDateOnly(this.leaveForm.startDate);
    const end = parseDateOnly(this.leaveForm.endDate);
    if (end < start) return 0;
    return this.countWorkingDays(start, end);
  }

  private countWorkingDays(start: Date, end: Date): number {
    const schedule = this.workSchedule();
    if (!schedule) return Math.round((end.getTime() - start.getTime()) / 86_400_000) + 1;
    let count = 0;
    const cursor = new Date(start);
    while (cursor <= end) {
      if (this.workScheduleService.isWorkingDay(schedule, cursor)) count++;
      cursor.setDate(cursor.getDate() + 1);
    }
    return count;
  }

  exceedsBalance(): boolean {
    const balance = this.selectedBalance();
    const days = this.requestedDays();
    return balance !== null && days > 0 && days > balance.remaining;
  }

  invalidDateRange(): boolean {
    return (
      !!this.leaveForm.startDate &&
      !!this.leaveForm.endDate &&
      parseDateOnly(this.leaveForm.endDate) < parseDateOnly(this.leaveForm.startDate)
    );
  }

  // "Consumed leave types" — replaces the old remaining-focused tiles with a
  // used/entitlement framing (ring + per-type bars). Remaining is still
  // readable at a glance (total minus the used figure shown), so nothing is
  // lost, and "how much have I used" is the more common thing to check.
  totalLeaveEntitlement = computed(() => this.balance().reduce((sum, b) => sum + b.entitlement + b.carriedForward, 0));
  totalLeaveUsed = computed(() => this.balance().reduce((sum, b) => sum + b.used, 0));
  totalLeaveRemaining = computed(() => this.totalLeaveEntitlement() - this.totalLeaveUsed());
  totalCarryOver = computed(() => this.balance().reduce((sum, b) => sum + b.carriedForward, 0));
  pendingLeaveCount = computed(() => this.leave().filter((r) => r.status === 'Pending').length);
  upcomingLeave = computed(() => {
    const today = todayIso();
    return this.leave()
      .filter(r => r.endDate >= today && (r.status === 'Approved' || r.status === 'Pending'))
      .slice()
      .sort((a, b) => a.startDate.localeCompare(b.startDate))
      .slice(0, 4);
  });
  showNetPay = signal(false);
  leaveUsedPct = computed(() => {
    const total = this.totalLeaveEntitlement();
    return total > 0 ? Math.min(100, Math.round((this.totalLeaveUsed() / total) * 100)) : 0;
  });

  balanceUsedPct(b: LeaveBalance): number {
    const total = b.entitlement + b.carriedForward;
    return total > 0 ? Math.min(100, Math.round((b.used / total) * 100)) : 0;
  }

  // Days of Approved leave per calendar month this year — a multi-day request
  // is attributed to whichever month(s) its days actually fall in, so a leave
  // spanning a month boundary splits correctly instead of counting entirely
  // against its start month.
  monthlyLeavePattern = computed<MonthlyLeaveBar[]>(() => {
    const year = new Date().getFullYear();
    const counts = new Array(12).fill(0) as number[];
    for (const r of this.leave()) {
      if (r.status !== 'Approved') continue;
      let cursor = parseDateOnly(r.startDate);
      const end = parseDateOnly(r.endDate);
      while (cursor <= end) {
        if (cursor.getFullYear() === year) counts[cursor.getMonth()] += 1;
        cursor = new Date(cursor.getFullYear(), cursor.getMonth(), cursor.getDate() + 1);
      }
    }
    const max = Math.max(1, ...counts);
    return counts.map((value, i) => ({
      label: new Date(2000, i, 1).toLocaleString('default', { month: 'short' }),
      value,
      pct: Math.round((value / max) * 100),
    }));
  });

  leaveDaysCount(request: LeaveRequest): number {
    return this.countWorkingDays(parseDateOnly(request.startDate), parseDateOnly(request.endDate));
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    // Load independently so leave day calculation works even if profile fails
    this.workScheduleService.getCached()
      .then(s => this.workSchedule.set(s))
      .catch(() => {});
    try {
      this.profile.set(await this.ess.getMyProfile());
      await Promise.all([
        this.refreshAttendance(),
        this.refreshLeave(),
        this.refreshBalance(),
        this.refreshGoals(),
        this.refreshReviews(),
        this.refreshAssets(),
        this.refreshSkills(),
        this.refreshCertifications(),
        this.skillService.getAll().then((s) => this.masterSkills.set(s)).catch(() => {}),
        this.refreshSurveys(),
        this.refreshAnnouncements(),
        this.refreshLeaveTypes(),
      ]);
    } catch {
      this.profile.set(null);
    } finally {
      this.loading.set(false);
    }

    if (this.profile()) {
      try {
        this.payslips.set(await this.ess.getMyPayslips());
      } catch {
        this.payslipsAvailable.set(false);
      }
    }

    this.notificationService.getRecent(5).then(n => this.recentNotifications.set(n)).catch(() => {});
  }

  private async refreshAttendance(): Promise<void> {
    this.attendance.set(await this.ess.getMyAttendance());
  }

  private async refreshLeave(): Promise<void> {
    this.leave.set(await this.ess.getMyLeave());
  }

  private async refreshBalance(): Promise<void> {
    this.balance.set(await this.ess.getMyLeaveBalance());
  }

  private async refreshLeaveTypes(): Promise<void> {
    const policies = await this.leavePolicyService.getAll();
    const active = policies.filter((p) => p.isActive);
    this.leaveTypeOptions.set(active.map((p) => ({ value: p.code, label: p.name })));
    if (active.length > 0 && !active.some((p) => p.code === this.leaveForm.leaveType)) {
      this.leaveForm.leaveType = active[0].code;
    }
  }

  private async refreshGoals(): Promise<void> {
    try { this.goals.set(await this.ess.getMyGoals()); } catch { /* permission not granted */ }
  }

  private async refreshReviews(): Promise<void> {
    try { this.reviews.set(await this.ess.getMyReviews()); } catch { /* permission not granted */ }
  }

  private async refreshAssets(): Promise<void> {
    this.assets.set(await this.ess.getMyAssets());
  }

  async acknowledgeAsset(asset: Asset): Promise<void> {
    this.acknowledgingAssetId.set(asset.id);
    try {
      await this.ess.acknowledgeAsset(asset.id);
      await this.refreshAssets();
      this.toast.success('Asset acknowledged.');
    } catch {
      this.toast.error('Could not acknowledge asset.');
    } finally {
      this.acknowledgingAssetId.set(null);
    }
  }

  private async refreshSkills(): Promise<void> {
    this.skills.set(await this.ess.getMySkills());
  }

  private async refreshCertifications(): Promise<void> {
    this.certifications.set(await this.ess.getMyCertifications());
  }

  private async refreshSurveys(): Promise<void> {
    this.surveys.set(await this.ess.getMyActiveSurveys());
  }

  private async refreshAnnouncements(): Promise<void> {
    try {
      this.announcements.set(await this.announcementService.getActive());
    } catch { /* silent — missing announcements don't break the workspace */ }
  }

  startSurveyResponse(survey: Survey): void {
    this.respondingSurveyId.set(survey.id);
    const answers: Record<string, number | null> = {};
    for (const q of survey.questions) answers[q.id] = null;
    this.surveyResponseForm[survey.id] = { answers, score: null, comment: '' };
  }

  cancelSurveyResponse(): void {
    this.respondingSurveyId.set(null);
  }

  surveyResponseReady(survey: Survey): boolean {
    const form = this.surveyResponseForm[survey.id];
    if (!form) return false;
    if (survey.questions.length > 0) {
      return survey.questions.every((q) => form.answers[q.id] !== null && form.answers[q.id] !== undefined);
    }
    return form.score !== null;
  }

  async submitSurveyResponse(survey: Survey): Promise<void> {
    const form = this.surveyResponseForm[survey.id];
    if (!form || !this.surveyResponseReady(survey)) return;

    this.submittingSurveyId.set(survey.id);
    try {
      if (survey.questions.length > 0) {
        const answers = survey.questions.map((q) => ({ questionId: q.id, score: form.answers[q.id] as number }));
        await this.ess.respondToSurvey(survey.id, answers, form.comment.trim() || null);
      } else {
        await this.ess.respondToSurveyLegacy(survey.id, form.score!, form.comment.trim() || null);
      }
      this.surveys.update((list) => list.filter((s) => s.id !== survey.id));
      this.respondingSurveyId.set(null);
      this.toast.success('Thanks — your response has been recorded anonymously.');
    } catch {
      this.toast.error('Could not submit your response.');
    } finally {
      this.submittingSurveyId.set(null);
    }
  }

  openAddSkill(): void {
    this.skillForm = { skillId: '', customSkillName: '', proficiency: 'Intermediate' };
    this.skillInputMode.set('pick');
    this.addingSkill.set(true);
  }

  async saveSkill(): Promise<void> {
    const isCustom = this.skillInputMode() === 'custom';
    const hasSkill = isCustom ? !!this.skillForm.customSkillName.trim() : !!this.skillForm.skillId;
    if (!hasSkill || !this.skillForm.proficiency) return;

    this.savingSkill.set(true);
    try {
      await this.ess.addMySkill({
        skillId: isCustom ? undefined : this.skillForm.skillId,
        skillName: isCustom ? this.skillForm.customSkillName.trim() : undefined,
        proficiency: this.skillForm.proficiency,
      });
      await this.refreshSkills();
      this.addingSkill.set(false);
      this.toast.success('Skill added.');
    } catch {
      this.toast.error('Could not add this skill.');
    } finally {
      this.savingSkill.set(false);
    }
  }

  async removeSkill(): Promise<void> {
    const skill = this.confirmDeleteSkill();
    if (!skill) return;
    this.confirmDeleteSkill.set(null);
    this.deletingSkillId.set(skill.id);
    try {
      await this.ess.removeMySkill(skill.id);
      this.skills.update((list) => list.filter((s) => s.id !== skill.id));
      this.toast.success('Skill removed.');
    } catch {
      this.toast.error('Could not remove this skill.');
    } finally {
      this.deletingSkillId.set(null);
    }
  }

  async addCertification(): Promise<void> {
    if (!this.certificationForm.name.trim() || !this.certificationForm.issuedOn) return;

    this.savingCertification.set(true);
    try {
      await this.ess.addMyCertification({
        name: this.certificationForm.name.trim(),
        issuingOrganization: this.certificationForm.issuingOrganization.trim() || null,
        issuedOn: this.certificationForm.issuedOn,
        expiresOn: this.certificationForm.expiresOn || null,
      });
      await this.refreshCertifications();
      this.addingCertification.set(false);
      this.certificationForm = { name: '', issuingOrganization: '', issuedOn: '', expiresOn: '' };
      this.toast.success('Certification added.');
    } catch {
      this.toast.error('Could not add this certification.');
    } finally {
      this.savingCertification.set(false);
    }
  }

  async deleteCertification(): Promise<void> {
    const certification = this.confirmDeleteCertification();
    if (!certification) return;
    this.confirmDeleteCertification.set(null);
    this.deletingCertificationId.set(certification.id);
    try {
      await this.ess.deleteMyCertification(certification.id);
      this.certifications.update((list) => list.filter((c) => c.id !== certification.id));
      this.toast.success('Certification deleted.');
    } catch {
      this.toast.error('Could not delete this certification.');
    } finally {
      this.deletingCertificationId.set(null);
    }
  }

  private getGpsCoords(): Promise<{ latitude: number; longitude: number } | null> {
    return new Promise((resolve, reject) => {
      if (!navigator.geolocation) { resolve(null); return; }
      navigator.geolocation.getCurrentPosition(
        (pos) => resolve({ latitude: pos.coords.latitude, longitude: pos.coords.longitude }),
        (err) => {
          if (err.code === GeolocationPositionError.PERMISSION_DENIED) {
            reject(new Error('location_denied'));
          } else {
            resolve(null);
          }
        },
        { timeout: 8000, maximumAge: 60_000 },
      );
    });
  }

  async checkIn(): Promise<void> {
    this.attendanceBusy.set(true);
    try {
      const coords = await this.getGpsCoords();
      await this.ess.checkIn(coords ?? undefined);
      await this.refreshAttendance();
    } catch (err) {
      if (err instanceof Error && err.message === 'location_denied') {
        this.toast.error('Location access is blocked. To enable it: click the lock icon in your browser address bar → Site settings → Allow Location.');
      } else {
        const msg = this.extractErrorMessage(err) ?? 'Check-in failed.';
        this.toast.error(msg);
      }
    } finally {
      this.attendanceBusy.set(false);
    }
  }

  async checkOut(): Promise<void> {
    this.attendanceBusy.set(true);
    try {
      await this.ess.checkOut();
      await this.refreshAttendance();
    } catch (err) {
      const msg = this.extractErrorMessage(err) ?? 'Check-out failed.';
      this.toast.error(msg);
    } finally {
      this.attendanceBusy.set(false);
    }
  }

  openLeaveModal(): void {
    this.leaveError.set('');
    this.showLeaveModal.set(true);
  }

  closeLeaveModal(): void {
    this.showLeaveModal.set(false);
  }

  async submitLeave(): Promise<void> {
    this.leaveError.set('');
    if (!this.leaveForm.startDate || !this.leaveForm.endDate || !this.leaveForm.reason.trim()) {
      this.leaveError.set('Fill in start date, end date, and a reason.');
      return;
    }
    if (this.invalidDateRange()) {
      this.leaveError.set('End date must be on or after the start date.');
      return;
    }

    this.leaveSubmitting.set(true);
    try {
      await this.ess.requestLeave(this.leaveForm);
      this.leaveForm = { leaveType: 'Casual', startDate: '', endDate: '', reason: '' };
      await this.refreshLeave();
      this.showLeaveModal.set(false);
    } catch (err) {
      this.leaveError.set(this.extractErrorMessage(err) ?? 'Could not submit that leave request.');
    } finally {
      this.leaveSubmitting.set(false);
    }
  }

  confirmCancelLeave(item: LeaveRequest): void {
    this.cancelLeaveTarget.set(item);
  }

  dismissCancelLeave(): void {
    this.cancelLeaveTarget.set(null);
  }

  async cancelLeave(): Promise<void> {
    const item = this.cancelLeaveTarget();
    if (!item) return;
    this.cancelLeaveTarget.set(null);
    await this.ess.cancelLeave(item.id);
    await this.refreshLeave();
  }

  statusTone(status: string): BadgeTone {
    return LEAVE_STATUS_TONE[status] ?? 'neutral';
  }

  async openPayslip(item: PayslipSummary): Promise<void> {
    this.expandedPayslipId.set(item.payrollRunId);
    if (this.payslipDetails()[item.payrollRunId]) return;

    this.loadingPayslipDetail.set(item.payrollRunId);
    try {
      const detail = await this.ess.getMyPayslip(item.payrollRunId);
      this.payslipDetails.update((map) => ({ ...map, [item.payrollRunId]: detail }));
    } finally {
      this.loadingPayslipDetail.set(null);
    }
  }

  closePayslipModal(): void {
    this.expandedPayslipId.set(null);
  }

  monthLabel(month: number): string {
    return new Date(2000, month - 1, 1).toLocaleString('default', { month: 'long' });
  }

  async downloadPayslip(item: PayslipSummary, event: Event): Promise<void> {
    event.stopPropagation();
    this.downloadingPayslipId.set(item.payrollRunId);
    try {
      const fileName = `Payslip-${this.monthLabel(item.payPeriodMonth)}-${item.payPeriodYear}.pdf`;
      await this.ess.downloadMyPayslipPdf(item.payrollRunId, fileName);
    } catch {
      this.toast.error('Could not download this payslip.');
    } finally {
      this.downloadingPayslipId.set(null);
    }
  }

  async addGoal(): Promise<void> {
    if (!this.goalForm.title.trim()) return;

    this.savingGoal.set(true);
    try {
      await this.ess.createGoal({
        title: this.goalForm.title.trim(),
        description: this.goalForm.description.trim() || null,
        dueDate: this.goalForm.dueDate || null,
      });
      this.goalForm = { title: '', description: '', dueDate: '' };
      this.addingGoal.set(false);
      await this.refreshGoals();
    } finally {
      this.savingGoal.set(false);
    }
  }

  async updateGoalProgress(goal: Goal, progressPercent: number): Promise<void> {
    this.updatingGoalId.set(goal.id);
    try {
      await this.ess.updateGoalProgress(goal.id, progressPercent);
      await this.refreshGoals();
    } finally {
      this.updatingGoalId.set(null);
    }
  }

  async cancelGoal(goal: Goal): Promise<void> {
    this.updatingGoalId.set(goal.id);
    try {
      await this.ess.cancelGoal(goal.id);
      await this.refreshGoals();
    } finally {
      this.updatingGoalId.set(null);
    }
  }

  goalStatusTone(status: string): BadgeTone {
    return status === 'Completed' ? 'success' : status === 'Cancelled' ? 'neutral' : 'warning';
  }

  openReview(review: Review): void {
    this.selectedReview.set(review);
  }

  closeReviewModal(): void {
    this.selectedReview.set(null);
  }

  async submitSelfAssessment(review: Review): Promise<void> {
    const draft = this.selfAssessmentDraft[review.id];
    if (!draft?.rating) return;

    this.submittingSelfAssessmentId.set(review.id);
    try {
      await this.ess.submitSelfAssessment(review.id, draft.rating, draft.comments.trim() || null);
      await this.refreshReviews();
      this.toast.success('Self-assessment submitted.');
    } catch {
      this.toast.error('Could not submit self-assessment.');
    } finally {
      this.submittingSelfAssessmentId.set(null);
    }
  }

  async acknowledgeReview(review: Review): Promise<void> {
    this.acknowledgingReviewId.set(review.id);
    try {
      await this.ess.acknowledgeReview(review.id, this.employeeCommentsDraft[review.id]?.trim() || null);
      await this.refreshReviews();
      this.closeReviewModal();
    } finally {
      this.acknowledgingReviewId.set(null);
    }
  }

  reviewStatusTone(status: string): BadgeTone {
    return status === 'Acknowledged' ? 'success' : 'warning';
  }

  startEditContactDetails(): void {
    const profile = this.profile();
    if (!profile) return;

    this.contactDetailsForm = {
      personalPhone: profile.personalPhone ?? '',
      personalEmail: profile.personalEmail ?? '',
      address: profile.address ?? '',
      emergencyContactName: profile.emergencyContactName ?? '',
      emergencyContactRelationship: profile.emergencyContactRelationship ?? '',
      emergencyContactPhone: profile.emergencyContactPhone ?? '',
    };
    this.editingContactDetails.set(true);
  }

  cancelEditContactDetails(): void {
    this.editingContactDetails.set(false);
  }

  async saveContactDetails(): Promise<void> {
    this.savingContactDetails.set(true);
    try {
      await this.ess.updateMyPersonalDetails({
        personalPhone: this.contactDetailsForm.personalPhone.trim() || null,
        personalEmail: this.contactDetailsForm.personalEmail.trim() || null,
        address: this.contactDetailsForm.address.trim() || null,
        emergencyContactName: this.contactDetailsForm.emergencyContactName.trim() || null,
        emergencyContactRelationship: this.contactDetailsForm.emergencyContactRelationship.trim() || null,
        emergencyContactPhone: this.contactDetailsForm.emergencyContactPhone.trim() || null,
      });
      this.profile.set(await this.ess.getMyProfile());
      this.editingContactDetails.set(false);
      this.toast.success('Contact details updated.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not update your contact details.');
    } finally {
      this.savingContactDetails.set(false);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
