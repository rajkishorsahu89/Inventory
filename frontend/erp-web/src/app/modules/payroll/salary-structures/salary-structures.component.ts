import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { SalaryStructure, SalaryStructureService } from './salary-structure.service';

@Component({
  selector: 'app-salary-structures',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './salary-structures.component.html',
})
export class SalaryStructuresComponent implements OnInit {
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly employeeService = inject(EmployeeService);

  structures = signal<SalaryStructure[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);

  search = signal('');

  filteredStructures = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.structures();
    return this.structures().filter((s) => this.employeeName(s.employeeId).toLowerCase().includes(term));
  });

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [structures, employees] = await Promise.all([this.salaryStructureService.getAll(), this.employeeService.getAll()]);
      this.structures.set(structures);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }
}
