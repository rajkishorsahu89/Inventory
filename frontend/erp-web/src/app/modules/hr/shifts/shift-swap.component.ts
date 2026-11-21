import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { ShiftSwapRequest, ShiftSwapService } from './shift-swap.service';

type SwapFilter = 'all' | 'pending' | 'approved' | 'rejected';

const FILTER_OPTIONS: SelectOption[] = [
  { value: 'all', label: 'All requests' },
  { value: 'pending', label: 'Pending / awaiting' },
  { value: 'approved', label: 'Approved' },
  { value: 'rejected', label: 'Rejected' },
];

@Component({
  selector: 'app-shift-swap',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, InputComponent, PageHeaderComponent,
    SelectComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './shift-swap.component.html',
})
export class ShiftSwapComponent implements OnInit {
  private readonly swapService = inject(ShiftSwapService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'HR' }, { label: 'Shift Swap' }];
  readonly FILTER_OPTIONS = FILTER_OPTIONS;

  loading = signal(true);
  submitting = signal(false);
  search = signal('');
  filter = signal<SwapFilter>('all');
  requests = signal<ShiftSwapRequest[]>([]);
  employees = signal<Employee[]>([]);
  showForm = signal(false);
  actionId = signal<string | null>(null);

  form = { requestingEmployeeId: '', targetEmployeeId: '', requestingDate: '', targetDate: '', note: '' };

  async ngOnInit(): Promise<void> {
    const [swaps, emps] = await Promise.all([
      this.swapService.getAll(undefined, true),
      this.employeeService.getAll(),
    ]);
    this.requests.set(swaps);
    this.employees.set(emps);
    this.loading.set(false);
  }

  get employeeOptions(): SelectOption[] {
    return this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }));
  }

  pending = computed(() => this.requests().filter((r) => r.status === 'Pending' || r.status === 'PeerApproved'));
  approved = computed(() => this.requests().filter((r) => r.status === 'Approved'));

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.requests().filter((r) => {
      const matchFilter =
        this.filter() === 'all' ||
        (this.filter() === 'pending' && (r.status === 'Pending' || r.status === 'PeerApproved')) ||
        (this.filter() === 'approved' && r.status === 'Approved') ||
        (this.filter() === 'rejected' && (r.status === 'Rejected' || r.status === 'Cancelled'));
      const matchSearch =
        !q ||
        r.requestingEmployeeName.toLowerCase().includes(q) ||
        r.targetEmployeeName.toLowerCase().includes(q);
      return matchFilter && matchSearch;
    });
  });

  statusTone(status: string): BadgeTone {
    if (status === 'Approved') return 'success';
    if (status === 'Rejected' || status === 'Cancelled') return 'danger';
    if (status === 'PeerApproved') return 'warning';
    return 'neutral';
  }

  statusLabel(status: string): string {
    if (status === 'PeerApproved') return 'Peer approved';
    return status;
  }

  async submit(): Promise<void> {
    if (!this.form.requestingEmployeeId || !this.form.targetEmployeeId ||
        !this.form.requestingDate || !this.form.targetDate) {
      this.toast.error('All fields except note are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await this.swapService.request({
        requestingEmployeeId: this.form.requestingEmployeeId,
        targetEmployeeId: this.form.targetEmployeeId,
        requestingDate: this.form.requestingDate,
        targetDate: this.form.targetDate,
        note: this.form.note.trim() || null,
      });
      this.toast.success('Shift swap request submitted.');
      this.showForm.set(false);
      this.form = { requestingEmployeeId: '', targetEmployeeId: '', requestingDate: '', targetDate: '', note: '' };
      this.requests.set(await this.swapService.getAll(undefined, true));
    } catch {
      this.toast.error('Could not submit shift swap request.');
    } finally {
      this.submitting.set(false);
    }
  }

  async peerApprove(id: string): Promise<void> {
    this.actionId.set(id);
    try {
      await this.swapService.peerApprove(id);
      this.toast.success('Peer approval recorded.');
      this.requests.set(await this.swapService.getAll(undefined, true));
    } catch {
      this.toast.error('Action failed.');
    } finally {
      this.actionId.set(null);
    }
  }

  async managerApprove(id: string): Promise<void> {
    this.actionId.set(id);
    try {
      await this.swapService.managerApprove(id);
      this.toast.success('Shift swap approved.');
      this.requests.set(await this.swapService.getAll(undefined, true));
    } catch {
      this.toast.error('Action failed.');
    } finally {
      this.actionId.set(null);
    }
  }

  async reject(id: string): Promise<void> {
    this.actionId.set(id);
    try {
      await this.swapService.reject(id, null);
      this.toast.success('Request rejected.');
      this.requests.set(await this.swapService.getAll(undefined, true));
    } catch {
      this.toast.error('Action failed.');
    } finally {
      this.actionId.set(null);
    }
  }
}
