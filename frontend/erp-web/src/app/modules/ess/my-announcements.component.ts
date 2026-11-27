import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { Announcement, AnnouncementService } from '../../core/announcements/announcement.service';

@Component({
  selector: 'app-my-announcements',
  standalone: true,
  imports: [DatePipe, FormsModule, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, TableToolbarComponent],
  templateUrl: './my-announcements.component.html',
})
export class MyAnnouncementsComponent implements OnInit {
  private readonly announcementSvc = inject(AnnouncementService);

  loading = signal(true);
  announcements = signal<Announcement[]>([]);
  search = model('');
  expandedId = signal<string | null>(null);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.announcements().filter(
      (a) => !q || a.title.toLowerCase().includes(q) || a.body.toLowerCase().includes(q),
    );
  });

  async ngOnInit(): Promise<void> {
    this.announcements.set(await this.announcementSvc.getActive());
    this.loading.set(false);
  }

  toggle(id: string): void {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  isExpired(a: Announcement): boolean {
    if (!a.expiresOn) return false;
    return new Date(a.expiresOn) < new Date();
  }
}
