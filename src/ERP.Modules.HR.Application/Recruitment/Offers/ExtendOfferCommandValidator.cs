using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public class ExtendOfferCommandValidator : AbstractValidator<ExtendOfferCommand>
{
    public ExtendOfferCommandValidator()
    {
        RuleFor(x => x.JobApplicationId).NotEmpty();
        RuleFor(x => x.OfferedCtc).GreaterThan(0);
    }
}
