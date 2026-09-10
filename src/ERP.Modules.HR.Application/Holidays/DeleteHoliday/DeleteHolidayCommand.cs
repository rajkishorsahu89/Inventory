using MediatR;

namespace ERP.Modules.HR.Application.Holidays.DeleteHoliday;

public record DeleteHolidayCommand(Guid HolidayId) : IRequest;
