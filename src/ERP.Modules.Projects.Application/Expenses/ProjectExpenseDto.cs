namespace ERP.Modules.Projects.Application.Expenses;

public record ProjectExpenseDto(
    Guid Id,
    Guid ProjectId,
    string Description,
    string Category,
    decimal Amount,
    DateOnly Date,
    string? Notes,
    DateTime CreatedAt);

public record CreateExpenseRequest(
    string Description,
    string Category,
    decimal Amount,
    DateOnly Date,
    string? Notes);

public record UpdateExpenseRequest(
    string Description,
    string Category,
    decimal Amount,
    DateOnly Date,
    string? Notes);

public record ProjectBudgetSummaryDto(
    Guid ProjectId,
    string ProjectName,
    decimal? Budget,
    decimal TotalExpenses,
    decimal? Remaining,
    decimal? UsedPercent,
    IReadOnlyList<ExpenseByCategoryDto> ByCategory);

public record ExpenseByCategoryDto(string Category, decimal Amount, int Count);

public interface IProjectExpenseService
{
    Task<IReadOnlyList<ProjectExpenseDto>> GetByProject(Guid projectId, CancellationToken ct);
    Task<ProjectBudgetSummaryDto?> GetBudgetSummary(Guid projectId, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, Guid projectId, CreateExpenseRequest request, CancellationToken ct);
    Task Update(Guid tenantId, Guid expenseId, UpdateExpenseRequest request, CancellationToken ct);
    Task Delete(Guid tenantId, Guid expenseId, CancellationToken ct);
}
