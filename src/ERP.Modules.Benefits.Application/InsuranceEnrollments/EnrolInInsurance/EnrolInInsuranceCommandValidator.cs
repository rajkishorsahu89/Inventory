using FluentValidation;

namespace ERP.Modules.Benefits.Application.InsuranceEnrollments.EnrolInInsurance;

public class EnrolInInsuranceCommandValidator : AbstractValidator<EnrolInInsuranceCommand>
{
    public EnrolInInsuranceCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.PlanId).NotEmpty();
    }
}
