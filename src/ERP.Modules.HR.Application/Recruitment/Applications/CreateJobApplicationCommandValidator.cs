using ERP.Modules.HR.Domain.Recruitment;
using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class CreateJobApplicationCommandValidator : AbstractValidator<CreateJobApplicationCommand>
{
    public CreateJobApplicationCommandValidator()
    {
        RuleFor(x => x.JobPostingId).NotEmpty();
        RuleFor(x => x.CandidateId).NotEmpty();
        RuleFor(x => x.Source).Must(BeAValidEnum).When(x => x.Source is not null)
            .WithMessage("Source is not a recognised value.");
        RuleFor(x => x.SourceDetail).MaximumLength(200);
    }

    private static bool BeAValidEnum(string? value)
        => value is not null && Enum.TryParse<ApplicationSource>(value, out _);
}
