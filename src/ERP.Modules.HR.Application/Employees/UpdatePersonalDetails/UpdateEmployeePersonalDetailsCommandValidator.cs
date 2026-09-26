using ERP.BuildingBlocks.Compliance;
using ERP.Modules.HR.Domain.Employees;
using FluentValidation;

namespace ERP.Modules.HR.Application.Employees.UpdatePersonalDetails;

public class UpdateEmployeePersonalDetailsCommandValidator : AbstractValidator<UpdateEmployeePersonalDetailsCommand>
{
    public UpdateEmployeePersonalDetailsCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Gender).Must(BeAValidEnum<Gender>).When(x => x.Gender is not null)
            .WithMessage("Gender is not a recognised value.");
        RuleFor(x => x.MaritalStatus).Must(BeAValidEnum<MaritalStatus>).When(x => x.MaritalStatus is not null)
            .WithMessage("Marital status is not a recognised value.");
        RuleFor(x => x.PersonalEmail).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.PersonalEmail));
        RuleFor(x => x.BloodGroup).MaximumLength(10);
        RuleFor(x => x.PersonalPhone).MaximumLength(30);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.EmergencyContactName).MaximumLength(200);
        RuleFor(x => x.EmergencyContactRelationship).MaximumLength(100);
        RuleFor(x => x.EmergencyContactPhone).MaximumLength(30);
        RuleFor(x => x.NationalId).MaximumLength(100);
        RuleFor(x => x.Pan).Must(Pan.IsValid).WithMessage("PAN must be in the format AAAAA9999A.");
        RuleFor(x => x.AadharNumber).MaximumLength(20);
        RuleFor(x => x.PassportNumber).MaximumLength(20);
        RuleFor(x => x.DrivingLicenseNumber).MaximumLength(20);
        RuleFor(x => x.BankAccountNumber).MaximumLength(30);
        RuleFor(x => x.BankIfscCode).Must(Ifsc.IsValid).WithMessage("IFSC code must be in the format AAAA0999999.");
        RuleFor(x => x.BankAccountHolderName).MaximumLength(200);
    }

    private static bool BeAValidEnum<TEnum>(string? value) where TEnum : struct, Enum
        => value is not null && Enum.TryParse<TEnum>(value, out _);
}
