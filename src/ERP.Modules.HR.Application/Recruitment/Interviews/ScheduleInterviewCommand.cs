using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public record ScheduleInterviewCommand(
    Guid JobApplicationId,
    Guid InterviewerEmployeeId,
    DateTimeOffset ScheduledAt,
    string? RoundLabel,
    string? Notes) : IRequest<Guid>;
