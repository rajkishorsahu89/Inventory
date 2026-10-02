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
  imports: [DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TextareaComponent],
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

  async remove(announcement: Announcement): Promise<void> {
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
