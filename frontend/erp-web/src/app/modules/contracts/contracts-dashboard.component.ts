import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { ContractSummary, ContractsService } from './contracts.service';

@Component({
  selector: 'app-contracts-dashboard',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './contracts-dashboard.component.html',
})
export class ContractsDashboardComponent implements OnInit {
  private svc = inject(ContractsService);
  private toast = inject(ToastService);
  private router = inject(Router);
  contracts = signal<ContractSummary[]>([]);
  expiring = signal<ContractSummary[]>([]);
  loading = signal(true);
  renewingId = signal<string | null>(null);

  readonly total = computed(() => this.contracts().length);
  readonly active = computed(() => this.contracts().filter(c => c.status === 'Active').length);
  readonly draft = computed(() => this.contracts().filter(c => c.status === 'Draft').length);
  readonly totalValue = computed(() =>
    this.contracts().filter(c => c.status === 'Active').reduce((s, c) => s + c.value, 0)
  );

  readonly pendingApproval = computed(() => this.contracts().filter(c => c.status === 'PendingApproval').length);
  readonly pendingSignature = computed(() => this.contracts().filter(c => c.status === 'PendingSignature').length);

  readonly recentContracts = computed(() =>
    [...this.contracts()]
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
      .slice(0, 6)
  );

  readonly typeBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const c of this.contracts()) map.set(c.contractType, (map.get(c.contractType) ?? 0) + 1);
    const total = this.total() || 1;
    return [...map.entries()]
      .map(([type, count]) => ({ type, count, pct: Math.round((count / total) * 100) }))
      .sort((a, b) => b.count - a.count)
      .slice(0, 6);
  });

  private static readonly STATUS_COLORS: Record<string, string> = {
    'Active': '#22c55e', 'Draft': '#6366f1', 'PendingApproval': '#f59e0b',
    'PendingSignature': '#8b5cf6', 'Terminated': '#ef4444',
  };

  readonly statusDistribution = computed(() => {
    const map = new Map<string, number>();
    for (const c of this.contracts()) map.set(c.status, (map.get(c.status) ?? 0) + 1);
    const total = this.total() || 1;
    return [...map.entries()]
      .map(([status, count]) => ({
        status, count,
        pct: Math.round((count / total) * 100),
        color: ContractsDashboardComponent.STATUS_COLORS[status] ?? '#94a3b8',
      }))
      .sort((a, b) => b.count - a.count);
  });

  readonly donutGradient = computed(() => {
    const dist = this.statusDistribution();
    let cur = 0;
    const stops = dist.map(d => {
      const s = `${d.color} ${cur}% ${cur + d.pct}%`;
      cur += d.pct;
      return s;
    });
    if (cur < 100) stops.push(`#e5e7eb ${cur}% 100%`);
    return `conic-gradient(${stops.join(', ')})`;
  });

  readonly valueByType = computed(() => {
    const map = new Map<string, number>();
    for (const c of this.contracts()) map.set(c.contractType, (map.get(c.contractType) ?? 0) + c.value);
    const max = Math.max(...map.values(), 1);
    return [...map.entries()]
      .map(([type, value]) => ({ type, value, pct: Math.round((value / max) * 100) }))
      .sort((a, b) => b.value - a.value)
      .slice(0, 6);
  });

  readonly monthlyActivity = computed(() => {
    const now = new Date();
    return Array.from({ length: 6 }, (_, i) => {
      const d = new Date(now.getFullYear(), now.getMonth() - (5 - i), 1);
      const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
      const matches = this.contracts().filter(c => c.createdAt.startsWith(key));
      const count = matches.length;
      const value = matches.reduce((s, c) => s + c.value, 0);
      return { label: d.toLocaleDateString('en-US', { month: 'short' }), count, value };
    });
  });

  readonly monthlyMax = computed(() => Math.max(...this.monthlyActivity().map(m => m.count), 1));
  readonly monthlyValueMax = computed(() => Math.max(...this.monthlyActivity().map(m => m.value), 1));

  readonly contractFunnel = computed(() => {
    const all = this.contracts();
    const stages = [
      { label: 'Draft',            key: 'Draft',            color: '#6366f1' },
      { label: 'Pending Approval', key: 'PendingApproval',  color: '#f59e0b' },
      { label: 'Pending Signature',key: 'PendingSignature', color: '#8b5cf6' },
      { label: 'Active',           key: 'Active',           color: '#22c55e' },
      { label: 'Terminated',       key: 'Terminated',       color: '#ef4444' },
    ];
    const max = Math.max(...stages.map(s => all.filter(c => c.status === s.key).length), 1);
    return stages.map(s => {
      const count = all.filter(c => c.status === s.key).length;
      return { ...s, count, pct: Math.round((count / max) * 100) };
    });
  });

  readonly topParties = computed(() => {
    const map = new Map<string, { value: number; count: number }>();
    for (const c of this.contracts()) {
      const e = map.get(c.partyName) ?? { value: 0, count: 0 };
      map.set(c.partyName, { value: e.value + c.value, count: e.count + 1 });
    }
    const max = Math.max(...[...map.values()].map(v => v.value), 1);
    return [...map.entries()]
      .map(([name, { value, count }]) => ({ name, value, count, pct: Math.round((value / max) * 100) }))
      .sort((a, b) => b.value - a.value)
      .slice(0, 5);
  });

  readonly partyTypeSplit = computed(() => {
    const all = this.contracts();
    return [
      { label: 'Customer', count: all.filter(c => c.partyType === 'Customer').length, color: '#6366f1' },
      { label: 'Supplier', count: all.filter(c => c.partyType === 'Supplier').length, color: '#f59e0b' },
      { label: 'Other', count: all.filter(c => c.partyType !== 'Customer' && c.partyType !== 'Supplier').length, color: '#94a3b8' },
    ];
  });

  async ngOnInit(): Promise<void> {
    try {
      const [all, exp] = await Promise.all([this.svc.getAll(), this.svc.getRenewalDue(30)]);
      this.contracts.set(all);
      this.expiring.set(exp);
    } finally { this.loading.set(false); }
  }

  formatInr(v: number): string {
    if (v >= 1_00_00_000) return '₹' + (v / 1_00_00_000).toFixed(1) + ' Cr';
    if (v >= 1_00_000)    return '₹' + (v / 1_00_000).toFixed(1) + ' L';
    return '₹' + v.toLocaleString('en-IN', { maximumFractionDigits: 0 });
  }

  async renew(id: string): Promise<void> {
    this.renewingId.set(id);
    try {
      const result = await this.svc.renew(id);
      this.toast.success('Renewal contract created as Draft.');
      await this.router.navigate(['/contracts/list']);
    } catch {
      this.toast.error('Could not create renewal contract.');
    } finally {
      this.renewingId.set(null);
    }
  }

  statusLabel(s: string): string {
    return s === 'PendingSignature' ? 'Pending Signature'
      : s === 'PendingApproval' ? 'Pending Approval'
      : s;
  }

  statusTone(s: string): 'success' | 'primary' | 'warning' | 'neutral' {
    if (s === 'Active') return 'success';
    if (s === 'Draft') return 'primary';
    if (s === 'PendingSignature') return 'warning';
    if (s === 'PendingApproval') return 'primary';
    if (s === 'Terminated') return 'warning';
    return 'neutral';
  }
}
