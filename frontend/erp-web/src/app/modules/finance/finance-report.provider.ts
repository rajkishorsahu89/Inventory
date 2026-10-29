import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { FinanceService } from './finance.service';
import { SalesService } from '../sales/sales.service';

@Injectable()
export class FinanceReportProvider implements AiReportProvider {
  readonly moduleId = 'finance';
  readonly moduleLabel = 'Finance';

  readonly templates: ReportTemplate[] = [
    {
      id: 'pl-summary',
      label: 'P&L Summary',
      description: 'Revenue, expenses and net income analysis',
      defaultPrompt: 'Summarise the Profit & Loss for this period. Is the business profitable? What are the top expense categories and how does revenue compare to costs?',
    },
    {
      id: 'cash-flow',
      label: 'Cash Flow',
      description: 'Operating, investing and financing cash flows',
      defaultPrompt: 'Analyse the cash flow position. Is operating cash flow positive? Are there any financing or investing activities that need attention?',
    },
    {
      id: 'balance-sheet',
      label: 'Balance Sheet Health',
      description: 'Assets, liabilities and equity position',
      defaultPrompt: 'Assess the balance sheet health. What is the debt-to-equity ratio? Are assets adequately funded and does the balance sheet balance?',
    },
    {
      id: 'ar-aging',
      label: 'AR Aging Analysis',
      description: 'Accounts receivable aging and collection risk',
      defaultPrompt: 'Analyse accounts receivable aging. How much is overdue and by how long? Identify high-risk invoices and recommend collection actions.',
    },
    {
      id: 'expense-breakdown',
      label: 'Expense Breakdown',
      description: 'Top expense accounts and cost drivers',
      defaultPrompt: 'Break down the top expense accounts for this period. Which categories drive the most cost and where are there opportunities to reduce spend?',
    },
  ];

  private readonly financeService = inject(FinanceService);
  private readonly salesService = inject(SalesService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const [accounts, entries, invoices] = await Promise.allSettled([
      this.financeService.getAccounts(),
      this.financeService.getJournalEntries(),
      this.salesService.getInvoices(),
    ]);

    const accts = accounts.status === 'fulfilled' ? accounts.value : [];
    const journalEntries = entries.status === 'fulfilled' ? entries.value : [];
    const invs = invoices.status === 'fulfilled' ? invoices.value : [];

    const posted = journalEntries.filter((e) => e.status === 'Posted');
    const typeMap = new Map(accts.map((a) => [a.id, a.type]));
    const nameMap = new Map(accts.map((a) => [a.id, a.name]));

    const currentYear = new Date().getFullYear();
    const yearEntries = posted.filter((e) => new Date(e.entryDate).getFullYear() === currentYear);

    let revenue = 0, expenses = 0;
    const expenseByAccount = new Map<string, number>();
    for (const entry of yearEntries) {
      for (const line of entry.lines) {
        const t = typeMap.get(line.accountId);
        if (t === 'Revenue') revenue += line.credit - line.debit;
        if (t === 'Expense') {
          const amt = line.debit - line.credit;
          expenses += amt;
          const name = nameMap.get(line.accountId) ?? line.accountId;
          expenseByAccount.set(name, (expenseByAccount.get(name) ?? 0) + amt);
        }
      }
    }

    const today = new Date();
    const openInvoices = invs.filter((i) => i.status !== 'Paid');
    const overdue90plus = openInvoices.filter((i) => {
      if (!i.dueDate) return false;
      return (today.getTime() - new Date(i.dueDate).getTime()) / 86400000 > 90;
    });

    return {
      period: currentYear,
      pnl: {
        revenue: Math.round(revenue),
        expenses: Math.round(expenses),
        netIncome: Math.round(revenue - expenses),
        profitMargin: revenue === 0 ? 0 : Math.round(((revenue - expenses) / revenue) * 100),
      },
      balanceSheet: {
        totalAssets: Math.round(accts.filter((a) => a.type === 'Asset').reduce((s, a) => s + a.balance, 0)),
        totalLiabilities: Math.round(accts.filter((a) => a.type === 'Liability').reduce((s, a) => s + a.balance, 0)),
        totalEquity: Math.round(accts.filter((a) => a.type === 'Equity').reduce((s, a) => s + a.balance, 0)),
      },
      ar: {
        openInvoices: openInvoices.length,
        totalOutstanding: Math.round(openInvoices.reduce((s, i) => s + (i.totalAmount - i.amountPaid), 0)),
        overdue90plusCount: overdue90plus.length,
        overdue90plusAmount: Math.round(overdue90plus.reduce((s, i) => s + (i.totalAmount - i.amountPaid), 0)),
      },
      topExpenses: [...expenseByAccount.entries()]
        .sort((a, b) => b[1] - a[1])
        .slice(0, 5)
        .map(([account, amount]) => ({ account, amount: Math.round(amount) })),
    };
  }
}
