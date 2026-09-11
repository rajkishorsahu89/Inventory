using ERP.Modules.HR.Domain.Recruitment;
using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class AdvanceApplicationStageCommandValidator : AbstractValidator<AdvanceApplicationStageCommand>
{
    public AdvanceApplicationStageCommandValidator()
    {
        RuleFor(x => x.Stage).IsEnumName(typeof(JobApplicationStage), caseSensitive: false);
    }
}
