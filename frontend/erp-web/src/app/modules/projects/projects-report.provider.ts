import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { ProjectService } from './project.service';

@Injectable()
export class ProjectsReportProvider implements AiReportProvider {
  readonly moduleId = 'projects';
  readonly moduleLabel = 'Projects';

  readonly templates: ReportTemplate[] = [
    {
      id: 'portfolio-health',
      label: 'Portfolio Health',
      description: 'Overall project status and completion rates',
      defaultPrompt:
        'Give a portfolio health overview including project status distribution, completion rates, overdue projects, and an overall portfolio health score.',
    },
    {
      id: 'budget-overview',
      label: 'Budget Overview',
      description: 'Budget allocation across active projects',
      defaultPrompt:
        'Analyse the portfolio budget allocation including total budgeted amount, distribution across active projects, and flag any projects without a budget set.',
    },
    {
      id: 'team-workload',
      label: 'Team Workload',
      description: 'Project distribution and member assignments',
      defaultPrompt:
        'Analyse team workload distribution. Identify projects with the most members, any projects running without assigned members, and overall team capacity signals.',
    },
    {
      id: 'delivery-risk',
      label: 'Delivery Risk',
      description: 'Overdue projects and timeline risks',
      defaultPrompt:
        'Identify delivery risks in the portfolio: overdue projects, projects nearing their end date, projects without a defined end date, and flag the highest-risk items.',
    },
  ];

  private readonly projectService = inject(ProjectService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const projects = await this.projectService.getAll().catch(() => []);

    const today = new Date().toISOString().split('T')[0];

    const byStatus = projects.reduce(
      (acc, p) => ({ ...acc, [p.status]: (acc[p.status] ?? 0) + 1 }),
      {} as Record<string, number>,
    );

    const overdue = projects.filter(
      (p) => p.status !== 'Completed' && !!p.endDate && p.endDate < today,
    );

    const active = projects.filter((p) => p.status === 'InProgress');
    const withBudget = projects.filter((p) => !!p.budget && p.budget > 0);
    const totalBudget = withBudget.reduce((s, p) => s + (p.budget ?? 0), 0);

    return {
      portfolio: {
        total: projects.length,
        byStatus,
        overdue: overdue.length,
        withBudget: withBudget.length,
        totalActiveBudget: totalBudget,
      },
      activeProjects: active.slice(0, 15).map((p) => ({
        name: p.name,
        status: p.status,
        budget: p.budget,
        startDate: p.startDate,
        endDate: p.endDate,
        memberCount: p.memberIds?.length ?? 0,
      })),
      overdueProjects: overdue.map((p) => ({
        name: p.name,
        endDate: p.endDate,
        memberCount: p.memberIds?.length ?? 0,
      })),
    };
  }
}
