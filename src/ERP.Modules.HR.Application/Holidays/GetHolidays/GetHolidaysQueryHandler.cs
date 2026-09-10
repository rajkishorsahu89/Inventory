using MediatR;

namespace ERP.Modules.HR.Application.Holidays.GetHolidays;

public class GetHolidaysQueryHandler : IRequestHandler<GetHolidaysQuery, IReadOnlyList<HolidayDto>>
{
    private readonly IHolidayReadService _holidayReadService;

    public GetHolidaysQueryHandler(IHolidayReadService holidayReadService)
    {
        _holidayReadService = holidayReadService;
    }

    public Task<IReadOnlyList<HolidayDto>> Handle(GetHolidaysQuery request, CancellationToken cancellationToken)
        => _holidayReadService.GetAll(cancellationToken);
}
