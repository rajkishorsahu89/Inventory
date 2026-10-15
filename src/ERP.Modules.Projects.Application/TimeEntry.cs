using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Projects.Application;

public class TimeEntry : Entity
{
    public Guid ProjectId { get; private set; }
    public string ProjectName { get; private set; } = null!;
    public string EmployeeName { get; private set; } = null!;
    public DateTime EntryDate { get; private set; }
    public decimal Hours { get; private set; }
    public string Description { get; private set; } = null!;
    public bool IsBillable { get; private set; }
    public decimal? BillingRate { get; private set; }
    public string Status { get; private set; } = "Draft";
    public DateTime CreatedAt { get; private set; }

    private TimeEntry() { }

    public static TimeEntry Create(Guid tenantId, Guid projectId, string projectName, string employeeName,
        DateTime entryDate, decimal hours, string description, bool isBillable, decimal? billingRate)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, ProjectId = projectId, ProjectName = projectName,
            EmployeeName = employeeName, EntryDate = entryDate, Hours = hours, Description = description,
            IsBillable = isBillable, BillingRate = billingRate, CreatedAt = DateTime.UtcNow };

    public void Approve() { if (Status == "Draft") Status = "Approved"; }

    public decimal BillableAmount => IsBillable && BillingRate.HasValue ? Math.Round(Hours * BillingRate.Value, 2) : 0;
}

public record TimeEntryDto(Guid Id, Guid ProjectId, string ProjectName, string EmployeeName,
    DateTime EntryDate, decimal Hours, string Description, bool IsBillable, decimal? BillingRate,
    string Status, decimal BillableAmount, DateTime CreatedAt);

public record LogTimeRequest(Guid ProjectId, string ProjectName, string EmployeeName,
    DateTime EntryDate, decimal Hours, string Description, bool IsBillable, decimal? BillingRate);

public record ProjectBillingSummary(Guid ProjectId, string ProjectName, decimal TotalHours,
    decimal BillableHours, decimal BillableAmount, int EntryCount);

public interface IProjectTimeService
{
    Task<IReadOnlyList<TimeEntryDto>> GetEntries(Guid projectId, CancellationToken ct);
    Task<IReadOnlyList<TimeEntryDto>> GetAllEntries(CancellationToken ct);
    Task<Guid> LogTime(Guid tenantId, LogTimeRequest request, CancellationToken ct);
    Task ApproveEntry(Guid id, CancellationToken ct);
    Task DeleteEntry(Guid id, CancellationToken ct);
    Task<ProjectBillingSummary?> GetBillingSummary(Guid projectId, CancellationToken ct);
}
