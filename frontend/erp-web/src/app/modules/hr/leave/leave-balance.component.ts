import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { ToastService } from '../../../core/toast/toast.service';
import { LeaveAdminService, LeaveBalance } from './leave-admin.service';
import { EmployeeService } from '../employees/employee.service';
import { Employee } from '../employees/employee.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import type { BadgeTone } from '../../../shared/components/badge.component';

interface EmployeeBalance {
  employee: Employee;
  balances: LeaveBalance[];
  loading: boolean;
  error: boolean;
}

@Component({
  selector: 'app-leave-balance',
  standalone: true,
  imports: [
    CommonModule, FormsModule, RouterLink,
    PageHeaderComponent, TableToolbarComponent, SkeletonComponent,
    EmptyStateComponent, BadgeComponent, ButtonComponent, IconComponent, InputComponent, SelectComponent, StatCardComponent,
  ],
  templateUrl: './leave-balance.component.html',
})
export class LeaveBalanceComponent implements OnInit {
  private readonly leaveSvc = inject(LeaveAdminService);
  private readonly empSvc = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  employees = signal<Employee[]>([]);
  rows = signal<EmployeeBalance[]>([]);
  loading = signal(true);
  search = signal('');
  yearStr = signal(String(new Date().getFullYear()));

  yearOptions: SelectOption[] = Array.from({ length: 5 }, (_, i) => {
    const y = new Date().getFullYear() - i;
    return { value: String(y), label: String(y) };
  });

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.rows().filter((r) => {
      const name = `${r.employee.firstName} ${r.employee.lastName}`.toLowerCase();
      const code = r.employee.employeeCode.toLowerCase();
      return name.includes(q) || code.includes(q);
    });
  });

  totalEmployees = computed(() => this.rows().length);
  fullyLoaded = computed(() => this.rows().every((r) => !r.loading));

  async ngOnInit() {
    this.loading.set(true);
    try {
      const emps = await this.empSvc.getAll();
      const active = emps.filter((e) => e.status === 'Active');
      this.employees.set(active);
      this.rows.set(active.map((e) => ({ employee: e, balances: [], loading: true, error: false })));
      this.loading.set(false);
      await this.loadBalances();
    } catch {
      this.loading.set(false);
    }
  }

  async reload() {
    this.rows.update((rs) => rs.map((r) => ({ ...r, loading: true, error: false, balances: [] })));
    await this.loadBalances();
  }

  private async loadBalances() {
    const year = parseInt(this.yearStr(), 10);
    await Promise.all(
      this.rows().map(async (row, i) => {
        try {
          const balances = await this.leaveSvc.getBalance(row.employee.id, year);
          this.rows.update((rs) => {
            const copy = [...rs];
            copy[i] = { ...copy[i], balances, loading: false, error: false };
            return copy;
          });
        } catch {
          this.rows.update((rs) => {
            const copy = [...rs];
            copy[i] = { ...copy[i], loading: false, error: true };
            return copy;
          });
        }
      }),
    );
  }

  // Carry-forward preview
  showCfPreview = signal(false);
  cfLoading = signal(false);
  cfRows = signal<{ employeeName: string; leaveType: string; remaining: number; willCarry: number }[]>([]);

  async openCfPreview(): Promise<void> {
    this.showCfPreview.set(true);
    if (this.cfRows().length > 0) return;
    this.cfLoading.set(true);
    try {
      const nextYear = parseInt(this.yearStr(), 10) + 1;
      const all = await Promise.all(
        this.employees().map(async (emp) => {
          try {
            const nextBalances = await this.leaveSvc.getBalance(emp.id, nextYear);
            return nextBalances
              .filter((b) => b.carriedForward > 0)
              .map((b) => ({
                employeeName: `${emp.firstName} ${emp.lastName}`,
                leaveType: b.leaveType,
                remaining: b.carriedForward,
                willCarry: b.carriedForward,
              }));
          } catch {
            return [];
          }
        }),
      );
      this.cfRows.set(all.flat());
    } finally {
      this.cfLoading.set(false);
    }
  }

  // Leave encashment
  encashModal = signal<{ employee: Employee; leaveType: string; maxDays: number } | null>(null);
  encashDays = signal(0);
  encashing = signal(false);

  async openEncash(employee: Employee, leaveType: string, remaining: number): Promise<void> {
    try {
      const balances = await this.leaveSvc.getEncashmentBalance(employee.id);
      const match = balances.find(b => b.leaveType === leaveType);
      const eligible = match?.eligibleDays ?? remaining;
      this.encashModal.set({ employee, leaveType, maxDays: eligible });
      this.encashDays.set(Math.min(1, eligible));
    } catch {
      this.toast.error('Could not load encashment balance.');
    }
  }

  closeEncash(): void {
    this.encashModal.set(null);
  }

  async confirmEncash(): Promise<void> {
    const modal = this.encashModal();
    if (!modal || this.encashDays() <= 0) return;
    this.encashing.set(true);
    try {
      await this.leaveSvc.encash(modal.employee.id, modal.leaveType, this.encashDays());
      this.toast.success(`Encashment request for ${this.encashDays()} day(s) submitted.`);
      this.encashModal.set(null);
    } catch {
      this.toast.error('Could not submit encashment request.');
    } finally {
      this.encashing.set(false);
    }
  }

  remainingTone(remaining: number, entitlement: number): BadgeTone {
    if (entitlement === 0) return 'primary';
    const pct = remaining / entitlement;
    if (pct > 0.5) return 'success';
    if (pct > 0.2) return 'warning';
    return 'danger' as BadgeTone;
  }

  usedPct(used: number, total: number): number {
    const t = total + used;
    return t === 0 ? 0 : Math.round((used / t) * 100);
  }

  donutDash(used: number, total: number): string {
    const r = 15.9155;
    const c = 2 * Math.PI * r; // ≈ 100
    const pct = total > 0 ? Math.min(used / total, 1) : 0;
    return `${+(pct * c).toFixed(2)} ${+c.toFixed(2)}`;
  }

  exportCsv(): void {
    const data: Record<string, string | number>[] = [];
    for (const row of this.filtered()) {
      for (const bal of row.balances) {
        data.push({
          'Employee Code': row.employee.employeeCode,
          Employee: `${row.employee.firstName} ${row.employee.lastName}`,
          'Leave Type': bal.leaveType,
          Entitlement: bal.entitlement,
          'Carried Forward': bal.carriedForward,
          Used: bal.used,
          Remaining: bal.remaining,
        });
      }
    }
    exportToCsv('leave-balances.csv', data);
  }
}
