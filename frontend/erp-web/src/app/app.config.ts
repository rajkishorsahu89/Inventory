import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { TitleStrategy } from '@angular/router';
import { ErpTitleStrategy } from './core/erp-title.strategy';
import { provideCharts, withDefaultRegisterables } from 'ng2-charts';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { unauthorizedInterceptor } from './core/auth/unauthorized.interceptor';
import { AI_REPORT_PROVIDERS } from './core/ai-report/ai-report.registry';
import { CrmReportProvider } from './modules/crm/crm-report.provider';
import { HrReportProvider } from './modules/hr/hr-report.provider';
import { PayrollReportProvider } from './modules/payroll/payroll-report.provider';
import { ProjectsReportProvider } from './modules/projects/projects-report.provider';
import { PurchasingReportProvider } from './modules/purchasing/purchasing-report.provider';
import { SalesReportProvider } from './modules/sales/sales-report.provider';
import { MaintenanceReportProvider } from './modules/maintenance/maintenance-report.provider';
import { SubscriptionsReportProvider } from './modules/subscriptions/subscriptions-report.provider';
import { FinanceReportProvider } from './modules/finance/finance-report.provider';
import { ProductionReportProvider } from './modules/production/production-report.provider';
import { ContractsReportProvider } from './modules/contracts/contracts-report.provider';
import { MarketingReportProvider } from './modules/marketing/marketing-report.provider';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor, unauthorizedInterceptor])),
    provideCharts(withDefaultRegisterables()),
    { provide: TitleStrategy, useClass: ErpTitleStrategy },
    { provide: AI_REPORT_PROVIDERS, useClass: CrmReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: MarketingReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: HrReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: PayrollReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: ProjectsReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: PurchasingReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: SalesReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: MaintenanceReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: SubscriptionsReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: FinanceReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: ProductionReportProvider, multi: true },
    { provide: AI_REPORT_PROVIDERS, useClass: ContractsReportProvider, multi: true },
  ],
};
