import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Announcement, AnnouncementService } from '../../../core/announcements/announcement.service';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { TextareaComponent } from '../../../shared/components/textarea.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';

function isExpired(announcement: Announcement): boolean {
  if (!announcement.expiresOn) return false;
  return new Date(announcement.expiresOn) < new Date(new Date().toISOString().slice(0, 10));
}

@Component({
  selector: 'app-announcements',
  standalone: true,
  imports: [DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TextareaComponent],
  templateUrl: './announcements.component.html',
})
export class AnnouncementsComponent implements OnInit {
  private readonly announcementService = inject(AnnouncementService);
  private readonly toast = inject(ToastService);

  announcements = signal<Announcement[]>([]);
  loading = signal(true);

  activeAnnouncementCount = computed(() => this.announcements().filter((a) => !isExpired(a)).length);
  expiredAnnouncementCount = computed(() => this.announcements().filter((a) => isExpired(a)).length);

  addingAnnouncement = signal(false);
  savingAnnouncement = signal(false);
  announcementForm = { title: '', body: '', expiresOn: '' };

  deletingId = signal<string | null>(null);
  confirmDeleteTarget = signal<Announcement | null>(null);

  editingAnnouncement = signal<Announcement | null>(null);
  savingEdit = signal(false);
  editForm = { title: '', body: '', expiresOn: '' };

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.announcements.set(await this.announcementService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  isExpired(announcement: Announcement): boolean {
    return isExpired(announcement);
  }

  async publish(): Promise<void> {
    if (!this.announcementForm.title.trim() || !this.announcementForm.body.trim()) return;

    this.savingAnnouncement.set(true);
    try {
      await this.announcementService.publish({
        title: this.announcementForm.title.trim(),
        body: this.announcementForm.body.trim(),
        expiresOn: this.announcementForm.expiresOn || null,
      });
      this.announcementForm = { title: '', body: '', expiresOn: '' };
      this.addingAnnouncement.set(false);
      await this.refresh();
      this.toast.success('Announcement published.');
    } catch {
      this.toast.error('Could not publish this announcement.');
    } finally {
      this.savingAnnouncement.set(false);
    }
  }

  openEdit(announcement: Announcement): void {
    this.editForm = {
      title: announcement.title,
      body: announcement.body,
      expiresOn: announcement.expiresOn ?? '',
    };
    this.editingAnnouncement.set(announcement);
  }

  async saveEdit(): Promise<void> {
    const ann = this.editingAnnouncement();
    if (!ann || !this.editForm.title.trim() || !this.editForm.body.trim()) return;

    this.savingEdit.set(true);
    try {
      await this.announcementService.update(ann.id, {
        title: this.editForm.title.trim(),
        body: this.editForm.body.trim(),
        expiresOn: this.editForm.expiresOn || null,
      });
      this.announcements.update((list) =>
        list.map((a) =>
          a.id === ann.id
            ? { ...a, title: this.editForm.title.trim(), body: this.editForm.body.trim(), expiresOn: this.editForm.expiresOn || null }
            : a,
        ),
      );
      this.editingAnnouncement.set(null);
      this.toast.success('Announcement updated.');
    } catch {
      this.toast.error('Could not update this announcement.');
    } finally {
      this.savingEdit.set(false);
    }
  }

  async remove(announcement: Announcement): Promise<void> {
    this.confirmDeleteTarget.set(null);
    this.deletingId.set(announcement.id);
    try {
      await this.announcementService.delete(announcement.id);
      this.announcements.update((list) => list.filter((a) => a.id !== announcement.id));
      this.toast.success('Announcement withdrawn.');
    } catch {
      this.toast.error('Could not withdraw this announcement.');
    } finally {
      this.deletingId.set(null);
    }
  }
}
