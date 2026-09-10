import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { AdminService, AuditLogEntry } from '../../core/admin/admin.service';

@Component({
  selector: 'app-audit-log',
  standalone: true,
  imports: [DatePipe],
  templateUrl: './audit-log.component.html',
})
export class AuditLogComponent implements OnInit {
  private readonly adminService = inject(AdminService);

  loading = signal(true);
  entries = signal<AuditLogEntry[]>([]);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.entries.set(await this.adminService.getAuditLog(100));
    } finally {
      this.loading.set(false);
    }
  }
}
