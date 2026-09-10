using FluentValidation;

namespace ERP.Modules.HR.Application.Holidays.AddHoliday;

public class AddHolidayCommandValidator : AbstractValidator<AddHolidayCommand>
{
    public AddHolidayCommandValidator()
    {
        RuleFor(x => x.Date).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}
