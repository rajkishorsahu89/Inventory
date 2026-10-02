using MediatR;

namespace ERP.Modules.HR.Application.Surveys.CreateSurvey;

public record CreateSurveyCommand(
    string Title,
    string? Description,
    // All optional: Question falls back to the frontend's default eNPS wording
    // when null; DepartmentId/BranchId being both null means the whole org;
    // ScheduledCloseDate being null means only the manual Close action ever
    // closes it.
    string? Question = null,
    Guid? DepartmentId = null,
    Guid? BranchId = null,
    DateOnly? ScheduledCloseDate = null,
    // Multi-question support: when Questions is non-empty, the survey shows one
    // 0-10 prompt per question instead of the single legacy Question field.
    IReadOnlyList<string>? Questions = null) : IRequest<Guid>;
