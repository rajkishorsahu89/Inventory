using ERP.Modules.Projects.Application.Expenses;
using ERP.Modules.Projects.Domain.Expenses;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class ProjectExpenseService : IProjectExpenseService
{
    private readonly ProjectsDbContext _db;

    public ProjectExpenseService(ProjectsDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProjectExpenseDto>> GetByProject(Guid projectId, CancellationToken ct)
        => await _db.Expenses
            .AsNoTracking()
            .Where(e => e.ProjectId == projectId)
            .OrderByDescending(e => e.Date)
            .Select(e => new ProjectExpenseDto(e.Id, e.ProjectId, e.Description, e.Category, e.Amount, e.Date, e.Notes, e.CreatedAt))
            .ToListAsync(ct);

    public async Task<ProjectBudgetSummaryDto?> GetBudgetSummary(Guid projectId, CancellationToken ct)
    {
        var project = await _db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == projectId, ct);
        if (project is null) return null;

        var expenses = await _db.Expenses.AsNoTracking()
            .Where(e => e.ProjectId == projectId)
            .ToListAsync(ct);

        var total = expenses.Sum(e => e.Amount);
        var byCategory = expenses
            .GroupBy(e => e.Category)
            .Select(g => new ExpenseByCategoryDto(g.Key, g.Sum(e => e.Amount), g.Count()))
            .OrderByDescending(g => g.Amount)
            .ToList();

        decimal? remaining = project.Budget.HasValue ? project.Budget.Value - total : null;
        decimal? usedPercent = project.Budget is > 0 ? Math.Round(total / project.Budget.Value * 100, 1) : null;

        return new ProjectBudgetSummaryDto(projectId, project.Name, project.Budget, total, remaining, usedPercent, byCategory);
    }

    public async Task<Guid> Create(Guid tenantId, Guid projectId, CreateExpenseRequest request, CancellationToken ct)
    {
        var expense = ProjectExpense.Create(tenantId, projectId, request.Description, request.Category,
            request.Amount, request.Date, request.Notes);
        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync(ct);
        return expense.Id;
    }

    public async Task Update(Guid tenantId, Guid expenseId, UpdateExpenseRequest request, CancellationToken ct)
    {
        var expense = await _db.Expenses.SingleOrDefaultAsync(e => e.Id == expenseId, ct)
            ?? throw new InvalidOperationException("Expense not found.");
        expense.Update(request.Description, request.Category, request.Amount, request.Date, request.Notes);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Guid tenantId, Guid expenseId, CancellationToken ct)
    {
        var expense = await _db.Expenses.SingleOrDefaultAsync(e => e.Id == expenseId, ct)
            ?? throw new InvalidOperationException("Expense not found.");
        _db.Expenses.Remove(expense);
        await _db.SaveChangesAsync(ct);
    }
}
