using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class CreateJobApplicationCommandValidator : AbstractValidator<CreateJobApplicationCommand>
{
    public CreateJobApplicationCommandValidator()
    {
        RuleFor(x => x.JobPostingId).NotEmpty();
        RuleFor(x => x.CandidateId).NotEmpty();
    }
}
