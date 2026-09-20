using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public record RecordExitInterviewCommand(
    Guid EmployeeId, string Reason, string Feedback, bool RehireEligible, string Sentiment) : IRequest<Guid>;
