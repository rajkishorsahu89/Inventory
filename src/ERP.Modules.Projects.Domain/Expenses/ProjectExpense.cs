using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Projects.Domain.Expenses;

public class ProjectExpense : Entity
{
    public Guid ProjectId { get; private set; }
    public string Description { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public decimal Amount { get; private set; }
    public DateOnly Date { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private ProjectExpense() { }

    public static ProjectExpense Create(Guid tenantId, Guid projectId, string description, string category,
        decimal amount, DateOnly date, string? notes = null)
    {
        if (string.IsNullOrWhiteSpace(description)) throw new DomainException("Expense description is required.");
        if (amount <= 0) throw new DomainException("Expense amount must be positive.");

        return new ProjectExpense
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProjectId = projectId,
            Description = description.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "Other" : category.Trim(),
            Amount = amount,
            Date = date,
            Notes = notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void Update(string description, string category, decimal amount, DateOnly date, string? notes)
    {
        if (string.IsNullOrWhiteSpace(description)) throw new DomainException("Expense description is required.");
        if (amount <= 0) throw new DomainException("Expense amount must be positive.");

        Description = description.Trim();
        Category = string.IsNullOrWhiteSpace(category) ? "Other" : category.Trim();
        Amount = amount;
        Date = date;
        Notes = notes?.Trim();
    }
}
