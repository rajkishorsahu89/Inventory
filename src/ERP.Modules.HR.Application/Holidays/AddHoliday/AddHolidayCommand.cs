using MediatR;

namespace ERP.Modules.HR.Application.Holidays.AddHoliday;

public record AddHolidayCommand(DateOnly Date, string Name) : IRequest<Guid>;
