using ERP.Modules.HR.Domain.Offboarding;
using FluentValidation;

namespace ERP.Modules.HR.Application.Offboarding;

public class RecordExitInterviewCommandValidator : AbstractValidator<RecordExitInterviewCommand>
{
    public RecordExitInterviewCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Feedback).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Reason).IsEnumName(typeof(ExitReason), caseSensitive: false);
        RuleFor(x => x.Sentiment).IsEnumName(typeof(ExitSentiment), caseSensitive: false);
    }
}
