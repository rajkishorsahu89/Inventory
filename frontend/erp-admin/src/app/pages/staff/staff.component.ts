import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../core/auth/auth.service';
import { InviteStaffRequest, StaffRole, StaffService, StaffUser } from '../../core/staff/staff.service';

interface InviteForm {
  email: string;
  firstName: string;
  lastName: string;
  password: string;
  role: StaffRole;
}

function emptyForm(): InviteForm {
  return { email: '', firstName: '', lastName: '', password: '', role: 'Support' };
}

@Component({
  selector: 'app-staff',
  standalone: true,
  imports: [DatePipe, FormsModule],
  templateUrl: './staff.component.html',
})
export class StaffComponent implements OnInit {
  private readonly staffService = inject(StaffService);
  protected readonly auth = inject(AuthService);

  loading = signal(true);
  staff = signal<StaffUser[]>([]);
  togglingId = signal<string | null>(null);

  inviting = signal(false);
  saving = signal(false);
  error = signal<string | null>(null);
  form = emptyForm();

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.staff.set(await this.staffService.list());
    } finally {
      this.loading.set(false);
    }
  }

  startInvite(): void {
    this.inviting.set(true);
    this.error.set(null);
    this.form = emptyForm();
  }

  cancelInvite(): void {
    this.inviting.set(false);
  }

  async submitInvite(): Promise<void> {
    this.saving.set(true);
    this.error.set(null);
    try {
      const request: InviteStaffRequest = { ...this.form };
      await this.staffService.invite(request);
      this.inviting.set(false);
      await this.refresh();
    } catch {
      this.error.set('Could not invite this staff member — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  async toggleActive(member: StaffUser): Promise<void> {
    this.togglingId.set(member.id);
    try {
      if (member.isActive) {
        await this.staffService.deactivate(member.id);
      } else {
        await this.staffService.reactivate(member.id);
      }
      await this.refresh();
    } finally {
      this.togglingId.set(null);
    }
  }
}
