import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ExpiringCertification, Skill, SkillService } from './skill.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-skills',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, PaginationComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './skills.component.html',
})
export class SkillsComponent implements OnInit {
  private readonly skillService = inject(SkillService);
  private readonly toast = inject(ToastService);

  skills = signal<Skill[]>([]);
  loading = signal(true);

  totalCount = computed(() => this.skills().length);
  categoryCount = computed(() => new Set(this.skills().map((s) => s.category).filter((c): c is string => !!c)).size);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedSkills = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.skills().slice(start, start + this.pageSize);
  });

  showAddModal = signal(false);
  savingSkill = signal(false);
  skillForm = { name: '', category: '' };
  deletingId = signal<string | null>(null);
  confirmingDelete = signal<Skill | null>(null);

  expiringCertifications = signal<ExpiringCertification[]>([]);
  readonly today = new Date().toISOString().slice(0, 10);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [skills, expiring] = await Promise.all([this.skillService.getAll(), this.skillService.getExpiringCertifications()]);
      this.skills.set(skills);
      this.expiringCertifications.set(expiring);
    } finally {
      this.loading.set(false);
    }
  }

  openAddModal(): void {
    this.skillForm = { name: '', category: '' };
    this.showAddModal.set(true);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  async addSkill(): Promise<void> {
    if (!this.skillForm.name.trim()) return;

    this.savingSkill.set(true);
    try {
      await this.skillService.create({ name: this.skillForm.name.trim(), category: this.skillForm.category.trim() || null });
      this.showAddModal.set(false);
      this.skills.set(await this.skillService.getAll());
      this.toast.success('Skill added.');
    } catch {
      this.toast.error('Could not add this skill — the name may already be in use.');
    } finally {
      this.savingSkill.set(false);
    }
  }

  askRemove(skill: Skill): void {
    this.confirmingDelete.set(skill);
  }

  cancelRemove(): void {
    this.confirmingDelete.set(null);
  }

  async confirmRemove(): Promise<void> {
    const skill = this.confirmingDelete();
    if (!skill) return;

    this.deletingId.set(skill.id);
    try {
      await this.skillService.delete(skill.id);
      this.skills.update((list) => list.filter((s) => s.id !== skill.id));
      this.confirmingDelete.set(null);
      this.toast.success('Skill deleted.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not delete this skill.');
    } finally {
      this.deletingId.set(null);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
