using ERP.Modules.HR.Domain.Recruitment;
using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public class CreateJobPostingCommandValidator : AbstractValidator<CreateJobPostingCommand>
{
    public CreateJobPostingCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(20000);
        RuleFor(x => x.EmploymentType).IsEnumName(typeof(EmploymentType), caseSensitive: false);
        RuleFor(x => x.PositionsCount).GreaterThanOrEqualTo(1);
    }
}
