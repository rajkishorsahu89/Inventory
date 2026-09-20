namespace ERP.Modules.HR.Application.Offboarding;

public record ExitInterviewDto(
    Guid Id,
    Guid EmployeeId,
    string Reason,
    string Feedback,
    bool RehireEligible,
    string Sentiment,
    Guid ConductedByUserId,
    DateTimeOffset ConductedAt);
