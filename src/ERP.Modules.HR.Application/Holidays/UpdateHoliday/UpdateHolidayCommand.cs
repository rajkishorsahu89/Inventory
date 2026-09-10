using MediatR;

namespace ERP.Modules.HR.Application.Holidays.UpdateHoliday;

public record UpdateHolidayCommand(Guid HolidayId, DateOnly Date, string Name) : IRequest;
