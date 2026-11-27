namespace ERP.Modules.Projects.Application.Projects.GetProjects;

public record ProjectDto(
    Guid Id,
    string Name,
    string Description,
    string Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal? Budget,
    Guid? OwnerId,
    Guid? ContractId,
    Guid? SalesOrderId,
    IReadOnlyList<Guid> MemberIds,
    DateTime CreatedAt);
