import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { HumanizeStatusPipe } from '../../shared/pipes/humanize-status.pipe';
import { CareersPage, CareersService } from './careers.service';

@Component({
  selector: 'app-careers',
  standalone: true,
  imports: [FormsModule, RouterLink, BrandLogoComponent, CardComponent, EmptyStateComponent, HumanizeStatusPipe, IconComponent, SkeletonComponent],
  templateUrl: './careers.component.html',
})
export class CareersComponent implements OnInit {
  private readonly careersService = inject(CareersService);
  private readonly route = inject(ActivatedRoute);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;
  readonly currentYear = new Date().getFullYear();

  loading = signal(true);
  notFound = signal(false);
  page = signal<CareersPage | null>(null);

  searchText = signal('');
  selectedDepartment = signal('');
  selectedJobType = signal('');

  departments = computed(() => {
    const names = (this.page()?.postings ?? [])
      .map((p) => p.departmentName)
      .filter((d): d is string => !!d);
    return [...new Set(names)].sort();
  });

  jobTypes = computed(() => {
    const types = (this.page()?.postings ?? []).map((p) => p.employmentType);
    return [...new Set(types)].sort();
  });

  filteredPostings = computed(() => {
    const postings = this.page()?.postings ?? [];
    const q = this.searchText().trim().toLowerCase();
    const dept = this.selectedDepartment();
    const type = this.selectedJobType();
    return postings.filter((p) => {
      if (q && !p.title.toLowerCase().includes(q)) return false;
      if (dept && p.departmentName !== dept) return false;
      if (type && p.employmentType !== type) return false;
      return true;
    });
  });

  get hasFilters(): boolean {
    return !!(this.searchText() || this.selectedDepartment() || this.selectedJobType());
  }

  clearFilters(): void {
    this.searchText.set('');
    this.selectedDepartment.set('');
    this.selectedJobType.set('');
  }

  async ngOnInit(): Promise<void> {
    try {
      this.page.set(await this.careersService.getCareersPage(this.organisationId));
    } catch {
      this.notFound.set(true);
    } finally {
      this.loading.set(false);
    }
  }
}
