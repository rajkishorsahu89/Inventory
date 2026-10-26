import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export type ProjectStatus = 'NotStarted' | 'InProgress' | 'OnHold' | 'Completed';
export type TaskStatus = 'ToDo' | 'InProgress' | 'Review' | 'Done';
export type TaskPriority = 'Low' | 'Medium' | 'High';

export interface Project {
  id: string;
  name: string;
  description: string;
  status: ProjectStatus;
  startDate: string;
  endDate: string | null;
  budget: number | null;
  ownerId: string | null;
  memberIds: string[];
  createdAt: string;
}

export interface CreateProjectRequest {
  name: string;
  description: string;
  status: ProjectStatus;
  startDate: string;
  endDate: string | null;
  budget: number | null;
  ownerId: string | null;
}

export interface ProjectTask {
  id: string;
  projectId: string;
  title: string;
  description: string;
  status: TaskStatus;
  priority: TaskPriority;
  assigneeId: string | null;
  dueDate: string | null;
  createdAt: string;
}

export interface CreateTaskRequest {
  title: string;
  description: string;
  status: TaskStatus;
  priority: TaskPriority;
  assigneeId: string | null;
  dueDate: string | null;
}

export interface UpdateTaskRequest {
  title: string;
  description: string;
  priority: TaskPriority;
  assigneeId: string | null;
  dueDate: string | null;
}

export interface TaskComment {
  id: string;
  taskId: string;
  text: string;
  authorId: string;
  authorName: string;
  createdAt: string;
}

export interface ProjectMilestone {
  id: string;
  projectId: string;
  title: string;
  dueDate: string;
  completedAt: string | null;
}

export interface CreateMilestoneRequest {
  title: string;
  dueDate: string;
}

export interface UpdateMilestoneRequest {
  title: string;
  dueDate: string;
}

export interface ProjectNote {
  id: string;
  projectId: string;
  text: string;
  authorName: string;
  createdAt: string;
}

@Injectable({ providedIn: 'root' })
export class ProjectService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/projects`;

  getAll(): Promise<Project[]> {
    return firstValueFrom(this.http.get<Project[]>(this.baseUrl));
  }

  getById(id: string): Promise<Project> {
    return firstValueFrom(this.http.get<Project>(`${this.baseUrl}/${id}`));
  }

  create(request: CreateProjectRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: CreateProjectRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }

  addMember(projectId: string, userId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${projectId}/members`, { userId }));
  }

  removeMember(projectId: string, userId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${projectId}/members/${userId}`));
  }

  getTasks(projectId: string): Promise<ProjectTask[]> {
    return firstValueFrom(this.http.get<ProjectTask[]>(`${this.baseUrl}/${projectId}/tasks`));
  }

  createTask(projectId: string, request: CreateTaskRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${projectId}/tasks`, request));
  }

  updateTask(projectId: string, taskId: string, request: UpdateTaskRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${projectId}/tasks/${taskId}`, request));
  }

  deleteTask(projectId: string, taskId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${projectId}/tasks/${taskId}`));
  }

  updateTaskStatus(projectId: string, taskId: string, status: TaskStatus): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${projectId}/tasks/${taskId}/status`, { status }));
  }

  getTaskComments(projectId: string, taskId: string): Promise<TaskComment[]> {
    return firstValueFrom(this.http.get<TaskComment[]>(`${this.baseUrl}/${projectId}/tasks/${taskId}/comments`));
  }

  addTaskComment(projectId: string, taskId: string, text: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${projectId}/tasks/${taskId}/comments`, { text }));
  }

  updateTaskComment(projectId: string, taskId: string, commentId: string, text: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${projectId}/tasks/${taskId}/comments/${commentId}`, { text }));
  }

  deleteTaskComment(projectId: string, taskId: string, commentId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${projectId}/tasks/${taskId}/comments/${commentId}`));
  }

  getMilestones(projectId: string): Promise<ProjectMilestone[]> {
    return firstValueFrom(this.http.get<ProjectMilestone[]>(`${this.baseUrl}/${projectId}/milestones`));
  }

  createMilestone(projectId: string, request: CreateMilestoneRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${projectId}/milestones`, request));
  }

  updateMilestone(projectId: string, milestoneId: string, request: UpdateMilestoneRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${projectId}/milestones/${milestoneId}`, request));
  }

  completeMilestone(projectId: string, milestoneId: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.baseUrl}/${projectId}/milestones/${milestoneId}/complete`, {}),
    );
  }

  deleteMilestone(projectId: string, milestoneId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${projectId}/milestones/${milestoneId}`));
  }

  getNotes(projectId: string): Promise<ProjectNote[]> {
    return firstValueFrom(this.http.get<ProjectNote[]>(`${this.baseUrl}/${projectId}/notes`));
  }

  addNote(projectId: string, text: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${projectId}/notes`, { text }));
  }

  updateNote(projectId: string, noteId: string, text: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${projectId}/notes/${noteId}`, { text }));
  }

  deleteNote(projectId: string, noteId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${projectId}/notes/${noteId}`));
  }

  getTimeEntries(projectId: string): Promise<TimeEntryDto[]> { return firstValueFrom(this.http.get<TimeEntryDto[]>(`${this.baseUrl}/${projectId}/time-entries`)); }
  getAllTimeEntries(): Promise<TimeEntryDto[]> { return firstValueFrom(this.http.get<TimeEntryDto[]>(`${this.baseUrl}/time-entries`)); }
  logTime(projectId: string, r: LogTimeRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.baseUrl}/${projectId}/time-entries`, r)); }
  approveTimeEntry(entryId: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.baseUrl}/time-entries/${entryId}/approve`, {})); }
  deleteTimeEntry(entryId: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/time-entries/${entryId}`)); }
  getBillingSummary(projectId: string): Promise<ProjectBillingSummary> { return firstValueFrom(this.http.get<ProjectBillingSummary>(`${this.baseUrl}/${projectId}/billing-summary`)); }
}

export interface TimeEntryDto { id: string; projectId: string; projectName: string; employeeName: string; entryDate: string; hours: number; description: string; isBillable: boolean; billingRate: number | null; status: string; billableAmount: number; createdAt: string; }
export interface LogTimeRequest { projectId: string; projectName: string; employeeName: string; entryDate: string; hours: number; description: string; isBillable: boolean; billingRate: number | null; }
export interface ProjectBillingSummary { projectId: string; projectName: string; totalHours: number; billableHours: number; billableAmount: number; entryCount: number; }
