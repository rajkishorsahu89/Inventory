import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ExpiringCertification, SkillService } from './skill.service';

const ISSUER_DOMAINS: Record<string, string> = {
  'microsoft': 'microsoft.com',
  'microsoft azure': 'azure.microsoft.com',
  'azure': 'azure.microsoft.com',
  'microsoft 365': 'microsoft.com',
  'google': 'google.com',
  'google cloud': 'cloud.google.com',
  'amazon': 'amazon.com',
  'amazon web services': 'aws.amazon.com',
  'aws': 'aws.amazon.com',
  'docker': 'docker.com',
  'oracle': 'oracle.com',
  'cisco': 'cisco.com',
  'comptia': 'comptia.org',
  'ibm': 'ibm.com',
  'salesforce': 'salesforce.com',
  'vmware': 'vmware.com',
  'red hat': 'redhat.com',
  'linux foundation': 'linuxfoundation.org',
  'hashicorp': 'hashicorp.com',
  'pmi': 'pmi.org',
  'scrum alliance': 'scrumalliance.org',
  'isaca': 'isaca.org',
  'isc2': 'isc2.org',
  '(isc)²': 'isc2.org',
  'ec-council': 'eccouncil.org',
  'kubernetes': 'kubernetes.io',
  'cncf': 'cncf.io',
  'terraform': 'terraform.io',
  'github': 'github.com',
  'gitlab': 'gitlab.com',
  'databricks': 'databricks.com',
  'snowflake': 'snowflake.com',
};

const WITHIN_OPTIONS: SelectOption[] = [
  { value: '30',  label: 'Next 30 days' },
  { value: '60',  label: 'Next 60 days' },
  { value: '90',  label: 'Next 90 days' },
  { value: '180', label: 'Next 6 months' },
  { value: '365', label: 'Next 12 months' },
];

@Component({
  selector: 'app-certifications',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './certifications.component.html',
})
export class CertificationsComponent implements OnInit {
  private readonly skillService = inject(SkillService);

  items = signal<ExpiringCertification[]>([]);
  loading = signal(true);
  search = signal('');
  withinDays = '365';

  readonly withinOptions = WITHIN_OPTIONS;

  readonly breadcrumbs = [
    { label: 'HR', routerLink: '/hr/dashboard' },
    { label: 'Skills', routerLink: '/hr/skills' },
    { label: 'Certifications' },
  ];

  employeesAffected = computed(() => new Set(this.items().map((c) => c.employeeId)).size);

  urgent = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() + 30);
    return this.items().filter((c) => new Date(c.expiresOn) <= cutoff).length;
  });

  filtered = computed(() => {
    const q = this.search().toLowerCase().trim();
    if (!q) return this.items();
    return this.items().filter(
      (c) =>
        c.employeeName.toLowerCase().includes(q) ||
        c.name.toLowerCase().includes(q) ||
        (c.issuingOrganization ?? '').toLowerCase().includes(q),
    );
  });

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      const data = await this.skillService.getExpiringCertifications(Number(this.withinDays));
      this.items.set(data);
    } finally {
      this.loading.set(false);
    }
  }

  issuerLogoUrl(issuingOrganization: string | null): string | null {
    if (!issuingOrganization) return null;
    const domain = ISSUER_DOMAINS[issuingOrganization.toLowerCase().trim()];
    return domain ? `https://www.google.com/s2/favicons?domain=${domain}&sz=32` : null;
  }

  issuerInitial(issuingOrganization: string | null): string {
    return issuingOrganization ? issuingOrganization.charAt(0).toUpperCase() : '?';
  }

  daysUntil(expiresOn: string): number {
    return Math.ceil((new Date(expiresOn).getTime() - Date.now()) / 86_400_000);
  }

  urgencyTone(expiresOn: string): BadgeTone {
    const days = this.daysUntil(expiresOn);
    if (days <= 14) return 'danger';
    if (days <= 30) return 'warning';
    return 'primary';
  }

  urgencyLabel(expiresOn: string): string {
    const days = this.daysUntil(expiresOn);
    if (days <= 0) return 'Expired';
    if (days === 1) return '1 day left';
    return `${days} days left`;
  }
}
