using MediatR;

namespace ERP.Modules.HR.Application.Holidays.GetHolidays;

public record GetHolidaysQuery : IRequest<IReadOnlyList<HolidayDto>>;
