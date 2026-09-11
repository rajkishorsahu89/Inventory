using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public record UpdateJobPostingCommand(
    Guid Id,
    string Title,
    Guid? DepartmentId,
    Guid? DesignationId,
    string? Description,
    string EmploymentType,
    int PositionsCount) : IRequest;
