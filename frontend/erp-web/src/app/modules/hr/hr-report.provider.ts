import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { EmployeeService } from './employees/employee.service';
import { LeaveAdminService } from './leave/leave-admin.service';

@Injectable()
export class HrReportProvider implements AiReportProvider {
  readonly moduleId = 'hr';
  readonly moduleLabel = 'HR';

  readonly templates: ReportTemplate[] = [
    {
      id: 'workforce-overview',
      label: 'Workforce Overview',
      description: 'Headcount, departments and status breakdown',
      defaultPrompt: 'Give a comprehensive workforce overview including headcount by department, employee status distribution, and recent joining trends.',
    },
    {
      id: 'leave-analysis',
      label: 'Leave Analysis',
      description: 'Leave patterns, pending approvals and trends',
      defaultPrompt: 'Analyse current leave patterns. Identify pending approvals, common leave types, and departments with high leave utilisation.',
    },
    {
      id: 'recruitment-pipeline',
      label: 'Recruitment Pipeline',
      description: 'Open positions and hiring funnel health',
      defaultPrompt: 'Summarise the current recruitment pipeline including open positions, candidate stages, and time-to-hire trends.',
    },
    {
      id: 'attrition-risk',
      label: 'Attrition & Retention',
      description: 'Employee tenure and attrition indicators',
      defaultPrompt: 'Analyse workforce tenure distribution and identify potential attrition risks based on department, designation, and joining patterns.',
    },
  ];

  private readonly employeeService = inject(EmployeeService);
  private readonly leaveAdminService = inject(LeaveAdminService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const [employees, leaveRequests] = await Promise.all([
      this.employeeService.getAll().catch(() => []),
      this.leaveAdminService.getAll().catch(() => []),
    ]);

    const active = employees.filter((e) => e.status === 'Active');
    const inactive = employees.filter((e) => e.status !== 'Active');

    const deptMap: Record<string, number> = {};
    for (const e of active) {
      const dept = e.departmentName ?? 'Unassigned';
      deptMap[dept] = (deptMap[dept] ?? 0) + 1;
    }

    const pendingLeaves = leaveRequests.filter((l) => l.status === 'Pending');
    const approvedLeaves = leaveRequests.filter((l) => l.status === 'Approved');

    return {
      employees: {
        total: employees.length,
        active: active.length,
        inactive: inactive.length,
        byDepartment: deptMap,
      },
      leave: {
        totalRequests: leaveRequests.length,
        pending: pendingLeaves.length,
        approved: approvedLeaves.length,
      },
    };
  }
}
