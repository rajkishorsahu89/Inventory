import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminService, OrganisationSummary } from '../../core/admin/admin.service';

@Component({
  selector: 'app-organisations',
  standalone: true,
  imports: [DatePipe, RouterLink],
  templateUrl: './organisations.component.html',
})
export class OrganisationsComponent implements OnInit {
  private readonly adminService = inject(AdminService);

  loading = signal(true);
  organisations = signal<OrganisationSummary[]>([]);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const orgs = await this.adminService.listOrganisations();
      this.organisations.set([...orgs].sort((a, b) => b.createdAt.localeCompare(a.createdAt)));
    } finally {
      this.loading.set(false);
    }
  }
}
