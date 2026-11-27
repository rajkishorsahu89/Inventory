import { Component, OnInit, computed, inject, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { EssService, TeamMember } from './ess.service';

@Component({
  selector: 'app-my-team',
  standalone: true,
  imports: [FormsModule, EmptyStateComponent, PageHeaderComponent, SkeletonComponent, TableToolbarComponent],
  templateUrl: './my-team.component.html',
})
export class MyTeamComponent implements OnInit {
  private readonly ess = inject(EssService);

  loading = signal(true);
  members = signal<TeamMember[]>([]);
  search = model('');

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.members().filter(
      (m) =>
        !q ||
        (m.firstName + ' ' + m.lastName).toLowerCase().includes(q) ||
        (m.email ?? '').toLowerCase().includes(q) ||
        (m.designationName ?? '').toLowerCase().includes(q) ||
        (m.departmentName ?? '').toLowerCase().includes(q),
    );
  });

  initials(m: TeamMember): string {
    return (m.firstName[0] ?? '') + (m.lastName[0] ?? '');
  }

  async ngOnInit(): Promise<void> {
    this.members.set(await this.ess.getMyTeamMembers());
    this.loading.set(false);
  }
}
