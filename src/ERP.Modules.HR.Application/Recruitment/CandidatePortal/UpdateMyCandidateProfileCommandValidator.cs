using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public class UpdateMyCandidateProfileCommandValidator : AbstractValidator<UpdateMyCandidateProfileCommand>
{
    public UpdateMyCandidateProfileCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(30);
    }
}
