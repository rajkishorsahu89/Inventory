namespace ERP.Modules.Projects.Application.Resources;

public record ResourceUtilisationDto(
    IReadOnlyList<MemberUtilisationDto> Members,
    DateOnly From,
    DateOnly To);

public record MemberUtilisationDto(
    string EmployeeName,
    decimal TotalHours,
    decimal BillableHours,
    IReadOnlyList<ProjectHoursDto> ByProject);

public record ProjectHoursDto(
    Guid ProjectId,
    string ProjectName,
    decimal Hours,
    decimal BillableHours);

public interface IResourceUtilisationService
{
    Task<ResourceUtilisationDto> GetUtilisation(DateOnly from, DateOnly to, CancellationToken ct);
}
