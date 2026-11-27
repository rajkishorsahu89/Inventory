import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { OrgUser, UsersService } from '../team/users.service';
import {
  CreateExpenseRequest,
  CreateMilestoneRequest,
  CreateProjectRequest,
  CreateTaskRequest,
  Project,
  ProjectBudgetSummary,
  ProjectExpense,
  ProjectHealth,
  ProjectMilestone,
  ProjectNote,
  ProjectService,
  ProjectStatus,
  ProjectTask,
  TaskAttachment,
  TaskComment,
  TaskPriority,
  TaskStatus,
  UpdateMilestoneRequest,
  UpdateTaskRequest,
} from './project.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

type Tab = 'overview' | 'tasks' | 'milestones' | 'notes' | 'members' | 'expenses' | 'health';

const STATUS_TONES: Record<string, BadgeTone> = {
  NotStarted: 'neutral',
  InProgress: 'primary',
  OnHold: 'warning',
  Completed: 'success',
};

const STATUS_LABELS: Record<string, string> = {
  NotStarted: 'Not Started',
  InProgress: 'In Progress',
  OnHold: 'On Hold',
  Completed: 'Completed',
};

const PRIORITY_TONES: Record<string, BadgeTone> = {
  Low: 'neutral',
  Medium: 'warning',
  High: 'danger',
};

const TASK_STATUSES: TaskStatus[] = ['ToDo', 'InProgress', 'Review', 'Done'];

const TASK_STATUS_LABELS: Record<string, string> = {
  ToDo: 'To Do',
  InProgress: 'In Progress',
  Review: 'Review',
  Done: 'Done',
};

@Component({
  selector: 'app-project-detail',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, DecimalPipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './project-detail.component.html',
})
export class ProjectDetailComponent implements OnInit {
  private readonly projectService = inject(ProjectService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  project = signal<Project | null>(null);
  users = signal<OrgUser[]>([]);

  tasks = signal<ProjectTask[]>([]);
  milestones = signal<ProjectMilestone[]>([]);
  notes = signal<ProjectNote[]>([]);
  tasksLoaded = signal(false);
  milestonesLoaded = signal(false);
  notesLoaded = signal(false);

  activeTab = signal<Tab>('overview');

  addingTask = signal(false);
  taskSaving = signal(false);
  taskForm: CreateTaskRequest = {
    title: '',
    description: '',
    status: 'ToDo',
    priority: 'Medium',
    assigneeId: null,
    dueDate: null,
    dependsOnTaskId: null,
  };

  addingMilestone = signal(false);
  milestoneSaving = signal(false);
  milestoneForm: CreateMilestoneRequest = { title: '', dueDate: '' };

  editingMilestone = signal<ProjectMilestone | null>(null);
  milestoneEditForm: UpdateMilestoneRequest = { title: '', dueDate: '' };
  milestoneEditSaving = signal(false);

  noteText = '';
  savingNote = signal(false);
  showNoteModal = signal(false);
  editingNoteId = signal<string | null>(null);
  noteModalText = '';

  draggingId = signal<string | null>(null);
  dragOverStatus = signal<string | null>(null);

  editingTask = signal<ProjectTask | null>(null);
  editTaskForm: UpdateTaskRequest = { title: '', description: '', priority: 'Medium', assigneeId: null, dueDate: null, dependsOnTaskId: null };
  editTaskSaving = signal(false);
  editTaskError = signal('');
  taskComments = signal<TaskComment[]>([]);
  commentsLoading = signal(false);
  commentText = '';
  commentSaving = signal(false);
  taskDetailTab = signal<'details' | 'comments' | 'attachments'>('details');

  editingCommentId = signal<string | null>(null);
  editCommentText = '';
  editCommentSaving = signal(false);

  editTaskStatus = signal<TaskStatus>('ToDo');

  // Attachments
  taskAttachments = signal<TaskAttachment[]>([]);
  attachmentsLoading = signal(false);
  attachmentUploading = signal(false);

  // Expenses
  expenses = signal<ProjectExpense[]>([]);
  budgetSummary = signal<ProjectBudgetSummary | null>(null);
  expensesLoaded = signal(false);
  expenseForm: CreateExpenseRequest = { description: '', category: 'Other', amount: 0, date: '', notes: null };
  showExpenseModal = signal(false);
  editingExpense = signal<ProjectExpense | null>(null);
  expenseSaving = signal(false);
  expenseError = signal('');
  deletingExpense = signal<ProjectExpense | null>(null);
  expenseDeleteSaving = signal(false);

  readonly expenseCategories = ['Labour', 'Materials', 'Travel', 'Software', 'Equipment', 'Other'];

  // Health
  health = signal<ProjectHealth | null>(null);
  healthLoaded = signal(false);

  showDeleteConfirm = signal(false);
  deleteProjectSaving = signal(false);

  deletingTask = signal<ProjectTask | null>(null);
  taskDeleteSaving = signal(false);
  deletingMilestone = signal<ProjectMilestone | null>(null);
  milestoneDeleteSaving = signal(false);
  deletingNote = signal<ProjectNote | null>(null);
  noteDeleteSaving = signal(false);
  taskViewMode = signal<'kanban' | 'list'>('kanban');

  showEditProjectModal = signal(false);
  editProjectSaving = signal(false);
  editProjectError = signal('');
  editProjectForm: CreateProjectRequest = {
    name: '', description: '', status: 'NotStarted' as ProjectStatus,
    startDate: '', endDate: null, budget: null, ownerId: null,
    contractId: null, salesOrderId: null,
  };

  showMembersModal = signal(false);
  membersSaving = signal(false);
  selectedMemberToAdd = signal('');
  memberSearchQuery = signal('');
  showMemberDropdown = signal(false);

  readonly nonMembers = computed(() => {
    const memberIds = this.project()?.memberIds ?? [];
    return this.users().filter((u) => !memberIds.includes(u.id));
  });

  readonly projectMembers = computed(() => {
    const ids = this.project()?.memberIds ?? [];
    return ids.map((id) => this.users().find((u) => u.id === id)).filter(Boolean) as OrgUser[];
  });

  readonly filteredNonMembers = computed(() => {
    const q = this.memberSearchQuery().toLowerCase().trim();
    const all = this.nonMembers();
    if (!q) return all.slice(0, 8);
    return all
      .filter((u) => `${u.firstName} ${u.lastName}`.toLowerCase().includes(q) || u.email.toLowerCase().includes(q))
      .slice(0, 8);
  });

  taskSearch = signal('');
  taskAssigneeFilter = signal('');
  taskPriorityFilter = signal<'All' | TaskPriority>('All');
  taskStatusFilter = signal<'All' | TaskStatus>('All');
  milestoneSearch = signal('');

  readonly filteredTasks = computed(() => {
    const term = this.taskSearch().trim().toLowerCase();
    const assignee = this.taskAssigneeFilter();
    const priority = this.taskPriorityFilter();
    const status = this.taskStatusFilter();
    return this.tasks().filter((t) => {
      if (assignee && t.assigneeId !== assignee) return false;
      if (priority !== 'All' && t.priority !== priority) return false;
      if (status !== 'All' && t.status !== status) return false;
      if (term && !t.title.toLowerCase().includes(term) && !t.description.toLowerCase().includes(term)) return false;
      return true;
    });
  });

  readonly filteredMilestones = computed(() => {
    const term = this.milestoneSearch().trim().toLowerCase();
    if (!term) return this.milestones();
    return this.milestones().filter((m) => m.title.toLowerCase().includes(term));
  });

  readonly taskColumns = computed(() =>
    TASK_STATUSES.map((status) => ({
      status,
      tasks: this.filteredTasks().filter((t) => t.status === status),
    })),
  );

  readonly hasTaskFilters = computed(() =>
    !!this.taskSearch().trim() || !!this.taskAssigneeFilter() || this.taskPriorityFilter() !== 'All' || this.taskStatusFilter() !== 'All',
  );

  readonly upcomingDeadlines = computed(() => {
    const today = new Date().toISOString().slice(0, 10);
    const cutoff = new Date(Date.now() + 14 * 86400000).toISOString().slice(0, 10);
    type DeadlineItem = { kind: 'task' | 'milestone'; id: string; title: string; dueDate: string; isOverdue: boolean };
    const items: DeadlineItem[] = [];
    for (const t of this.tasks()) {
      if (t.dueDate && t.status !== 'Done' && t.dueDate <= cutoff)
        items.push({ kind: 'task', id: t.id, title: t.title, dueDate: t.dueDate, isOverdue: t.dueDate < today });
    }
    for (const m of this.milestones()) {
      if (!m.completedAt && m.dueDate <= cutoff)
        items.push({ kind: 'milestone', id: m.id, title: m.title, dueDate: m.dueDate, isOverdue: m.dueDate < today });
    }
    return items.sort((a, b) => a.dueDate.localeCompare(b.dueDate)).slice(0, 8);
  });

  readonly sortedTasksForList = computed(() => {
    const today = new Date().toISOString().slice(0, 10);
    const pri: Record<string, number> = { High: 0, Medium: 1, Low: 2 };
    return [...this.filteredTasks()].sort((a, b) => {
      const ao = !!(a.dueDate && a.status !== 'Done' && a.dueDate < today);
      const bo = !!(b.dueDate && b.status !== 'Done' && b.dueDate < today);
      if (ao !== bo) return ao ? -1 : 1;
      if (a.dueDate && b.dueDate) return a.dueDate.localeCompare(b.dueDate);
      if (a.dueDate) return -1;
      if (b.dueDate) return 1;
      return (pri[a.priority] ?? 1) - (pri[b.priority] ?? 1);
    });
  });

  readonly projectStatusOptions = [
    { value: 'NotStarted', label: 'Not Started' },
    { value: 'InProgress', label: 'In Progress' },
    { value: 'OnHold', label: 'On Hold' },
    { value: 'Completed', label: 'Completed' },
  ];

  readonly taskStatusOptions = TASK_STATUSES.map((s) => ({ value: s, label: TASK_STATUS_LABELS[s] ?? s }));
  readonly taskStatusFilterOptions = [
    { value: 'All', label: 'All' },
    ...TASK_STATUSES.map((s) => ({ value: s, label: TASK_STATUS_LABELS[s] ?? s })),
  ];
  readonly priorityOptions = [
    { value: 'Low', label: 'Low' },
    { value: 'Medium', label: 'Medium' },
    { value: 'High', label: 'High' },
  ];
  readonly assigneeOptions = computed(() => [
    { value: '', label: 'Unassigned' },
    ...this.users().map((u) => ({ value: u.id, label: `${u.firstName} ${u.lastName}` })),
  ]);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [project, users, tasks, milestones, notes] = await Promise.all([
        this.projectService.getById(this.id),
        this.usersService.getAll().catch(() => [] as OrgUser[]),
        this.projectService.getTasks(this.id).catch(() => []),
        this.projectService.getMilestones(this.id).catch(() => []),
        this.projectService.getNotes(this.id).catch(() => []),
      ]);
      this.project.set(project);
      this.users.set(users);
      this.tasks.set(tasks);
      this.tasksLoaded.set(true);
      this.milestones.set(milestones);
      this.milestonesLoaded.set(true);
      this.notes.set(notes);
      this.notesLoaded.set(true);
    } finally {
      this.loading.set(false);
    }
  }

  async switchTab(tab: Tab): Promise<void> {
    this.activeTab.set(tab);
    if (tab === 'tasks' && !this.tasksLoaded()) await this.loadTasks();
    if (tab === 'milestones' && !this.milestonesLoaded()) await this.loadMilestones();
    if (tab === 'notes' && !this.notesLoaded()) await this.loadNotes();
    if (tab === 'expenses' && !this.expensesLoaded()) await this.loadExpenses();
    if (tab === 'health' && !this.healthLoaded()) await this.loadHealth();
  }

  private async loadExpenses(): Promise<void> {
    const [expenses, budget] = await Promise.all([
      this.projectService.getExpenses(this.id).catch(() => []),
      this.projectService.getBudgetSummary(this.id).catch(() => null),
    ]);
    this.expenses.set(expenses);
    this.budgetSummary.set(budget);
    this.expensesLoaded.set(true);
  }

  private async loadHealth(): Promise<void> {
    const h = await this.projectService.getProjectHealth(this.id).catch(() => null);
    this.health.set(h);
    this.healthLoaded.set(true);
  }

  openAddExpense(): void {
    this.editingExpense.set(null);
    this.expenseForm = { description: '', category: 'Other', amount: 0, date: new Date().toISOString().slice(0, 10), notes: null };
    this.expenseError.set('');
    this.showExpenseModal.set(true);
  }

  openEditExpense(e: ProjectExpense): void {
    this.editingExpense.set(e);
    this.expenseForm = { description: e.description, category: e.category, amount: e.amount, date: e.date, notes: e.notes };
    this.expenseError.set('');
    this.showExpenseModal.set(true);
  }

  async saveExpense(): Promise<void> {
    if (!this.expenseForm.description.trim() || !this.expenseForm.amount) {
      this.expenseError.set('Description and amount are required.');
      return;
    }
    this.expenseSaving.set(true);
    this.expenseError.set('');
    try {
      const editing = this.editingExpense();
      if (editing) {
        await this.projectService.updateExpense(this.id, editing.id, this.expenseForm);
      } else {
        await this.projectService.createExpense(this.id, this.expenseForm);
      }
      this.toast.success(editing ? 'Expense updated.' : 'Expense added.');
      this.showExpenseModal.set(false);
      this.expensesLoaded.set(false);
      await this.loadExpenses();
    } catch {
      this.expenseError.set('Could not save expense.');
    } finally {
      this.expenseSaving.set(false);
    }
  }

  async confirmDeleteExpense(): Promise<void> {
    const e = this.deletingExpense();
    if (!e) return;
    this.expenseDeleteSaving.set(true);
    try {
      await this.projectService.deleteExpense(this.id, e.id);
      this.toast.success('Expense deleted.');
      this.deletingExpense.set(null);
      this.expensesLoaded.set(false);
      await this.loadExpenses();
    } catch {
      this.toast.error('Could not delete expense.');
    } finally {
      this.expenseDeleteSaving.set(false);
    }
  }

  async loadTaskAttachments(taskId: string): Promise<void> {
    this.attachmentsLoading.set(true);
    try {
      this.taskAttachments.set(await this.projectService.getAttachments(this.id, taskId));
    } finally {
      this.attachmentsLoading.set(false);
    }
  }

  async uploadAttachment(taskId: string, event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    this.attachmentUploading.set(true);
    try {
      await this.projectService.uploadAttachment(this.id, taskId, file);
      this.toast.success('File attached.');
      await this.loadTaskAttachments(taskId);
    } catch {
      this.toast.error('Could not upload file.');
    } finally {
      this.attachmentUploading.set(false);
      input.value = '';
    }
  }

  async deleteAttachment(taskId: string, attachmentId: string): Promise<void> {
    try {
      await this.projectService.deleteAttachment(this.id, taskId, attachmentId);
      this.taskAttachments.update((list) => list.filter((a) => a.id !== attachmentId));
    } catch {
      this.toast.error('Could not delete attachment.');
    }
  }

  attachmentDownloadUrl(taskId: string, attachmentId: string): string {
    return this.projectService.attachmentDownloadUrl(this.id, taskId, attachmentId);
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1048576) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / 1048576).toFixed(1) + ' MB';
  }

  healthTone(status: string): BadgeTone {
    return status === 'OnTrack' ? 'success' : status === 'AtRisk' ? 'warning' : 'danger';
  }

  private async loadTasks(): Promise<void> {
    const tasks = await this.projectService.getTasks(this.id).catch(() => []);
    this.tasks.set(tasks);
    this.tasksLoaded.set(true);
  }

  private async loadMilestones(): Promise<void> {
    const milestones = await this.projectService.getMilestones(this.id).catch(() => []);
    this.milestones.set(milestones);
    this.milestonesLoaded.set(true);
  }

  async loadNotes(): Promise<void> {
    const notes = await this.projectService.getNotes(this.id).catch(() => []);
    this.notes.set(notes);
    this.notesLoaded.set(true);
  }

  openAddTask(status: TaskStatus = 'ToDo'): void {
    this.taskForm = {
      title: '',
      description: '',
      status,
      priority: 'Medium',
      assigneeId: null,
      dueDate: null,
      dependsOnTaskId: null,
    };
    this.addingTask.set(true);
  }

  async saveTask(): Promise<void> {
    if (!this.taskForm.title.trim()) return;
    this.taskSaving.set(true);
    try {
      await this.projectService.createTask(this.id, {
        ...this.taskForm,
        assigneeId: this.taskForm.assigneeId || null,
        dueDate: this.taskForm.dueDate || null,
      });
      this.toast.success('Task added.');
      this.addingTask.set(false);
      await this.loadTasks();
    } catch {
      this.toast.error('Could not add this task.');
    } finally {
      this.taskSaving.set(false);
    }
  }

  async advanceTask(task: ProjectTask): Promise<void> {
    const idx = TASK_STATUSES.indexOf(task.status);
    if (idx >= TASK_STATUSES.length - 1) return;
    const next = TASK_STATUSES[idx + 1];
    try {
      await this.projectService.updateTaskStatus(this.id, task.id, next);
      this.tasks.update((list) => list.map((t) => (t.id === task.id ? { ...t, status: next } : t)));
    } catch {
      this.toast.error('Could not update task status.');
    }
  }

  openAddMilestone(): void {
    this.milestoneForm = { title: '', dueDate: '' };
    this.addingMilestone.set(true);
  }

  async saveMilestone(): Promise<void> {
    if (!this.milestoneForm.title.trim() || !this.milestoneForm.dueDate) return;
    this.milestoneSaving.set(true);
    try {
      await this.projectService.createMilestone(this.id, this.milestoneForm);
      this.toast.success('Milestone added.');
      this.addingMilestone.set(false);
      await this.loadMilestones();
    } catch {
      this.toast.error('Could not add this milestone.');
    } finally {
      this.milestoneSaving.set(false);
    }
  }

  async completeMilestone(milestone: ProjectMilestone): Promise<void> {
    try {
      await this.projectService.completeMilestone(this.id, milestone.id);
      this.milestones.update((list) =>
        list.map((m) =>
          m.id === milestone.id ? { ...m, completedAt: new Date().toISOString() } : m,
        ),
      );
      this.toast.success('Milestone completed!');
    } catch {
      this.toast.error('Could not complete this milestone.');
    }
  }

  requestDeleteTask(task: ProjectTask): void {
    if (this.editingTask()?.id === task.id) this.editingTask.set(null);
    this.deletingTask.set(task);
  }

  async confirmDeleteTask(): Promise<void> {
    const task = this.deletingTask();
    if (!task) return;
    this.taskDeleteSaving.set(true);
    try {
      await this.projectService.deleteTask(this.id, task.id);
      this.tasks.update((list) => list.filter((t) => t.id !== task.id));
      this.toast.success('Task deleted.');
      this.deletingTask.set(null);
    } catch {
      this.toast.error('Could not delete this task.');
    } finally {
      this.taskDeleteSaving.set(false);
    }
  }

  openEditMilestone(milestone: ProjectMilestone): void {
    this.editingMilestone.set(milestone);
    this.milestoneEditForm = { title: milestone.title, dueDate: milestone.dueDate };
  }

  async saveEditMilestone(): Promise<void> {
    const milestone = this.editingMilestone();
    if (!milestone || !this.milestoneEditForm.title.trim() || !this.milestoneEditForm.dueDate) return;
    this.milestoneEditSaving.set(true);
    try {
      await this.projectService.updateMilestone(this.id, milestone.id, this.milestoneEditForm);
      this.milestones.update((list) =>
        list.map((m) =>
          m.id === milestone.id
            ? { ...m, title: this.milestoneEditForm.title, dueDate: this.milestoneEditForm.dueDate }
            : m,
        ),
      );
      this.toast.success('Milestone updated.');
      this.editingMilestone.set(null);
    } catch {
      this.toast.error('Could not update this milestone.');
    } finally {
      this.milestoneEditSaving.set(false);
    }
  }

  requestDeleteMilestone(milestone: ProjectMilestone): void {
    this.deletingMilestone.set(milestone);
  }

  async confirmDeleteMilestone(): Promise<void> {
    const m = this.deletingMilestone();
    if (!m) return;
    this.milestoneDeleteSaving.set(true);
    try {
      await this.projectService.deleteMilestone(this.id, m.id);
      this.milestones.update((list) => list.filter((x) => x.id !== m.id));
      this.toast.success('Milestone deleted.');
      this.deletingMilestone.set(null);
    } catch {
      this.toast.error('Could not delete this milestone.');
    } finally {
      this.milestoneDeleteSaving.set(false);
    }
  }

  async saveNote(): Promise<void> {
    const text = this.noteText.trim();
    if (!text) return;
    this.savingNote.set(true);
    try {
      await this.projectService.addNote(this.id, text);
      this.toast.success('Note saved.');
      this.noteText = '';
      await this.loadNotes();
    } catch {
      this.toast.error('Could not save this note.');
    } finally {
      this.savingNote.set(false);
    }
  }

  openMembersModal(): void {
    this.selectedMemberToAdd.set('');
    this.showMembersModal.set(true);
  }

  async addMember(): Promise<void> {
    const userId = this.selectedMemberToAdd();
    if (!userId) return;
    this.membersSaving.set(true);
    try {
      await this.projectService.addMember(this.id, userId);
      const updated = await this.projectService.getById(this.id);
      this.project.set(updated);
      this.selectedMemberToAdd.set('');
      this.toast.success('Member added.');
    } catch {
      this.toast.error('Could not add this member.');
    } finally {
      this.membersSaving.set(false);
    }
  }

  async addMemberById(userId: string): Promise<void> {
    this.membersSaving.set(true);
    try {
      await this.projectService.addMember(this.id, userId);
      const updated = await this.projectService.getById(this.id);
      this.project.set(updated);
      this.memberSearchQuery.set('');
      this.showMemberDropdown.set(false);
      this.toast.success('Member added.');
    } catch {
      this.toast.error('Could not add this member.');
    } finally {
      this.membersSaving.set(false);
    }
  }

  closeMemberDropdownDelayed(): void {
    setTimeout(() => this.showMemberDropdown.set(false), 150);
  }

  async removeMember(userId: string): Promise<void> {
    this.membersSaving.set(true);
    try {
      await this.projectService.removeMember(this.id, userId);
      const updated = await this.projectService.getById(this.id);
      this.project.set(updated);
      this.toast.success('Member removed.');
    } catch {
      this.toast.error('Could not remove this member.');
    } finally {
      this.membersSaving.set(false);
    }
  }

  openEditProject(): void {
    const p = this.project();
    if (!p) return;
    this.editProjectForm = {
      name: p.name,
      description: p.description,
      status: p.status,
      startDate: p.startDate,
      endDate: p.endDate,
      budget: p.budget,
      ownerId: p.ownerId,
      contractId: p.contractId,
      salesOrderId: p.salesOrderId,
    };
    this.editProjectError.set('');
    this.showEditProjectModal.set(true);
  }

  async saveEditProject(): Promise<void> {
    if (!this.editProjectForm.name.trim()) {
      this.editProjectError.set('Project name is required.');
      return;
    }
    this.editProjectSaving.set(true);
    this.editProjectError.set('');
    try {
      await this.projectService.update(this.id, {
        ...this.editProjectForm,
        endDate: this.editProjectForm.endDate || null,
        budget: this.editProjectForm.budget != null ? Number(this.editProjectForm.budget) : null,
        ownerId: this.editProjectForm.ownerId || null,
      });
      this.toast.success('Project updated.');
      this.showEditProjectModal.set(false);
      const updated = await this.projectService.getById(this.id);
      this.project.set(updated);
    } catch {
      this.editProjectError.set('Could not update this project. Try again.');
    } finally {
      this.editProjectSaving.set(false);
    }
  }

  openDeleteConfirm(): void {
    this.showDeleteConfirm.set(true);
  }

  async confirmDeleteProject(): Promise<void> {
    this.deleteProjectSaving.set(true);
    try {
      await this.projectService.delete(this.id);
      this.toast.success('Project deleted.');
      this.router.navigate(['/projects']);
    } catch {
      this.toast.error('Could not delete this project.');
      this.showDeleteConfirm.set(false);
    } finally {
      this.deleteProjectSaving.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  statusLabel(status: string): string {
    return STATUS_LABELS[status] ?? status;
  }

  taskStatusLabel(status: string): string {
    return TASK_STATUS_LABELS[status] ?? status;
  }

  taskStatusTone(status: string): BadgeTone {
    return ({ ToDo: 'neutral', InProgress: 'primary', Review: 'warning', Done: 'success' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  colAccentClass(status: string): string {
    return ({ ToDo: 'bg-slate-400', InProgress: 'bg-blue-500', Review: 'bg-violet-500', Done: 'bg-emerald-500' } as Record<string, string>)[status] ?? 'bg-gray-300';
  }

  colCountClass(status: string): string {
    return ({
      ToDo:       'rounded-full px-2 py-0.5 text-[11px] font-semibold bg-slate-100 text-slate-600',
      InProgress: 'rounded-full px-2 py-0.5 text-[11px] font-semibold bg-blue-100 text-blue-700',
      Review:     'rounded-full px-2 py-0.5 text-[11px] font-semibold bg-violet-100 text-violet-700',
      Done:       'rounded-full px-2 py-0.5 text-[11px] font-semibold bg-emerald-100 text-emerald-700',
    } as Record<string, string>)[status] ?? 'rounded-full px-2 py-0.5 text-[11px] font-semibold bg-surface text-fg-muted border border-border';
  }

  colContainerClass(status: string): string {
    const base = 'w-72 shrink-0 flex flex-col rounded-2xl border transition-all duration-150 ';
    return base + (this.dragOverStatus() === status
      ? 'border-primary/40 bg-primary/5 ring-2 ring-primary/20 shadow-md'
      : 'border-border/60 bg-surface-hover/30');
  }

  priorityTone(priority: string): BadgeTone {
    return PRIORITY_TONES[priority] ?? 'neutral';
  }

  ownerName(ownerId: string | null): string {
    if (!ownerId) return 'Unassigned';
    const user = this.users().find((u) => u.id === ownerId);
    return user ? `${user.firstName} ${user.lastName}` : 'Unassigned';
  }

  assigneeName(assigneeId: string | null): string {
    if (!assigneeId) return 'Unassigned';
    const user = this.users().find((u) => u.id === assigneeId);
    return user ? `${user.firstName} ${user.lastName}` : 'Unassigned';
  }

  milestoneIsOverdue(milestone: ProjectMilestone): boolean {
    if (milestone.completedAt) return false;
    return milestone.dueDate < new Date().toISOString().slice(0, 10);
  }

  taskIsOverdue(task: ProjectTask): boolean {
    if (!task.dueDate || task.status === 'Done') return false;
    return task.dueDate < new Date().toISOString().slice(0, 10);
  }

  clearTaskFilters(): void {
    this.taskSearch.set('');
    this.taskAssigneeFilter.set('');
    this.taskPriorityFilter.set('All');
    this.taskStatusFilter.set('All');
  }

  nextTaskStatus(current: TaskStatus): TaskStatus | null {
    const idx = TASK_STATUSES.indexOf(current);
    return idx < TASK_STATUSES.length - 1 ? TASK_STATUSES[idx + 1] : null;
  }

  openEditTask(task: ProjectTask): void {
    this.editingTask.set(task);
    this.editTaskStatus.set(task.status);
    this.editTaskForm = {
      title: task.title,
      description: task.description,
      priority: task.priority,
      assigneeId: task.assigneeId,
      dueDate: task.dueDate,
      dependsOnTaskId: task.dependsOnTaskId,
    };
    this.editTaskError.set('');
    this.taskDetailTab.set('details');
    this.taskComments.set([]);
    this.taskAttachments.set([]);
    this.loadTaskComments(task.id);
    this.loadTaskAttachments(task.id);
  }

  async loadTaskComments(taskId: string): Promise<void> {
    this.commentsLoading.set(true);
    try {
      const comments = await this.projectService.getTaskComments(this.id, taskId);
      this.taskComments.set(comments);
    } finally {
      this.commentsLoading.set(false);
    }
  }

  async saveEditTask(): Promise<void> {
    const task = this.editingTask();
    if (!task || !this.editTaskForm.title.trim()) {
      this.editTaskError.set('Title is required.');
      return;
    }
    this.editTaskSaving.set(true);
    this.editTaskError.set('');
    try {
      const newStatus = this.editTaskStatus();
      const ops: Promise<unknown>[] = [
        this.projectService.updateTask(this.id, task.id, {
          ...this.editTaskForm,
          assigneeId: this.editTaskForm.assigneeId || null,
          dueDate: this.editTaskForm.dueDate || null,
        }),
      ];
      if (newStatus !== task.status) {
        ops.push(this.projectService.updateTaskStatus(this.id, task.id, newStatus));
      }
      await Promise.all(ops);
      this.toast.success('Task updated.');
      this.editingTask.set(null);
      await this.loadTasks();
    } catch {
      this.editTaskError.set('Could not update this task.');
    } finally {
      this.editTaskSaving.set(false);
    }
  }

  async saveComment(): Promise<void> {
    const task = this.editingTask();
    const text = this.commentText.trim();
    if (!task || !text) return;
    this.commentSaving.set(true);
    try {
      await this.projectService.addTaskComment(this.id, task.id, text);
      this.commentText = '';
      await this.loadTaskComments(task.id);
    } catch {
      this.toast.error('Could not post comment.');
    } finally {
      this.commentSaving.set(false);
    }
  }

  startEditComment(comment: TaskComment): void {
    this.editingCommentId.set(comment.id);
    this.editCommentText = comment.text;
  }

  cancelEditComment(): void {
    this.editingCommentId.set(null);
    this.editCommentText = '';
  }

  async saveEditComment(): Promise<void> {
    const task = this.editingTask();
    const commentId = this.editingCommentId();
    const text = this.editCommentText.trim();
    if (!task || !commentId || !text) return;
    this.editCommentSaving.set(true);
    try {
      await this.projectService.updateTaskComment(this.id, task.id, commentId, text);
      this.editingCommentId.set(null);
      await this.loadTaskComments(task.id);
    } catch {
      this.toast.error('Could not update comment.');
    } finally {
      this.editCommentSaving.set(false);
    }
  }

  async deleteComment(comment: TaskComment): Promise<void> {
    const task = this.editingTask();
    if (!task) return;
    try {
      await this.projectService.deleteTaskComment(this.id, task.id, comment.id);
      this.taskComments.update((list) => list.filter((c) => c.id !== comment.id));
    } catch {
      this.toast.error('Could not delete comment.');
    }
  }

  requestDeleteNote(note: ProjectNote): void {
    this.deletingNote.set(note);
  }

  async confirmDeleteNote(): Promise<void> {
    const note = this.deletingNote();
    if (!note) return;
    this.noteDeleteSaving.set(true);
    try {
      await this.projectService.deleteNote(this.id, note.id);
      this.notes.update((list) => list.filter((n) => n.id !== note.id));
      this.toast.success('Note deleted.');
      this.deletingNote.set(null);
    } catch {
      this.toast.error('Could not delete note.');
    } finally {
      this.noteDeleteSaving.set(false);
    }
  }

  openNoteModal(note?: ProjectNote): void {
    this.editingNoteId.set(note?.id ?? null);
    this.noteModalText = note?.text ?? '';
    this.showNoteModal.set(true);
  }

  async saveNoteModal(): Promise<void> {
    const text = this.noteModalText.trim();
    if (!text) return;
    this.savingNote.set(true);
    const editId = this.editingNoteId();
    try {
      if (editId) {
        await this.projectService.updateNote(this.id, editId, text);
        this.toast.success('Note updated.');
      } else {
        await this.projectService.addNote(this.id, text);
        this.toast.success('Note saved.');
      }
      this.showNoteModal.set(false);
      this.noteModalText = '';
      await this.loadNotes();
    } catch {
      this.toast.error('Could not save this note.');
    } finally {
      this.savingNote.set(false);
    }
  }

  onDragStart(event: DragEvent, task: ProjectTask): void {
    this.draggingId.set(task.id);
    event.dataTransfer?.setData('text/plain', task.id);
    (event.currentTarget as HTMLElement).style.opacity = '0.5';
  }

  onDragEnd(event: DragEvent): void {
    this.draggingId.set(null);
    this.dragOverStatus.set(null);
    (event.currentTarget as HTMLElement).style.opacity = '';
  }

  onDragOver(event: DragEvent, status: string): void {
    event.preventDefault();
    this.dragOverStatus.set(status);
  }

  onDragLeave(event: DragEvent): void {
    const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
    if (event.clientX < rect.left || event.clientX > rect.right ||
        event.clientY < rect.top || event.clientY > rect.bottom) {
      this.dragOverStatus.set(null);
    }
  }

  async onDrop(event: DragEvent, targetStatus: TaskStatus): Promise<void> {
    event.preventDefault();
    this.dragOverStatus.set(null);
    const taskId = this.draggingId();
    this.draggingId.set(null);
    if (!taskId) return;
    const task = this.tasks().find((t) => t.id === taskId);
    if (!task || task.status === targetStatus) return;
    try {
      await this.projectService.updateTaskStatus(this.id, taskId, targetStatus);
      this.tasks.update((list) => list.map((t) => t.id === taskId ? { ...t, status: targetStatus } : t));
    } catch {
      this.toast.error('Could not move this task.');
    }
  }

  readonly overviewStats = computed(() => {
    const t = this.tasks();
    const m = this.milestones();
    const today = new Date().toISOString().slice(0, 10);
    const total = t.length;
    const todo = t.filter((x) => x.status === 'ToDo').length;
    const inProgress = t.filter((x) => x.status === 'InProgress').length;
    const review = t.filter((x) => x.status === 'Review').length;
    const done = t.filter((x) => x.status === 'Done').length;
    const overdueTasks = t.filter((x) => !!x.dueDate && x.status !== 'Done' && x.dueDate < today).length;
    const highPriorityOpen = t.filter((x) => x.priority === 'High' && x.status !== 'Done').length;
    const completionPct = total > 0 ? Math.round((done / total) * 100) : 0;
    const completedMilestones = m.filter((x) => !!x.completedAt).length;
    const overdueMilestones = m.filter((x) => this.milestoneIsOverdue(x)).length;
    return { total, todo, inProgress, review, done, completionPct, completedMilestones, overdueMilestones, totalMilestones: m.length, overdueTasks, highPriorityOpen };
  });

  readonly priorityBreakdown = computed(() => {
    const open = this.tasks().filter((t) => t.status !== 'Done');
    const total = open.length;
    const high = open.filter((t) => t.priority === 'High').length;
    const medium = open.filter((t) => t.priority === 'Medium').length;
    const low = open.filter((t) => t.priority === 'Low').length;
    return { total, high, medium, low };
  });

  readonly assigneeWorkload = computed(() => {
    const map = new Map<string, { name: string; todo: number; inProgress: number; review: number; done: number }>();
    for (const t of this.tasks()) {
      const key = t.assigneeId ?? '__unassigned__';
      if (!map.has(key)) {
        map.set(key, { name: t.assigneeId ? this.assigneeName(t.assigneeId) : 'Unassigned', todo: 0, inProgress: 0, review: 0, done: 0 });
      }
      const e = map.get(key)!;
      if (t.status === 'ToDo') e.todo++;
      else if (t.status === 'InProgress') e.inProgress++;
      else if (t.status === 'Review') e.review++;
      else if (t.status === 'Done') e.done++;
    }
    return [...map.values()]
      .map((e) => ({ ...e, total: e.todo + e.inProgress + e.review + e.done, open: e.todo + e.inProgress + e.review }))
      .sort((a, b) => b.open - a.open)
      .slice(0, 6);
  });

  readonly donutSegments = computed(() => {
    const s = this.overviewStats();
    if (s.total === 0) return [];
    const r = 40;
    const circ = 2 * Math.PI * r;
    const segments = [
      { status: 'ToDo',       count: s.todo,       color: '#94a3b8' },
      { status: 'InProgress', count: s.inProgress, color: '#3b82f6' },
      { status: 'Review',     count: s.review,     color: '#8b5cf6' },
      { status: 'Done',       count: s.done,       color: '#10b981' },
    ].filter((x) => x.count > 0);
    let cumPct = 0;
    return segments.map((x) => {
      const pct = x.count / s.total;
      const arcLen = pct * circ;
      const rotation = cumPct * 360 - 90;
      cumPct += pct;
      return { ...x, dasharray: `${arcLen} ${circ}`, rotation };
    });
  });

  timelineProgress(startDate: string, endDate: string): number {
    const start = new Date(startDate).getTime();
    const end = new Date(endDate).getTime();
    const now = Date.now();
    if (now <= start) return 0;
    if (now >= end) return 100;
    return Math.round(((now - start) / (end - start)) * 100);
  }

  daysRemaining(endDate: string): number {
    return Math.ceil((new Date(endDate).getTime() - Date.now()) / 86400000);
  }
}
