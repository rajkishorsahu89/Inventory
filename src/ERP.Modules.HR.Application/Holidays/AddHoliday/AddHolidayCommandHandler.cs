using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Holidays;
using MediatR;

namespace ERP.Modules.HR.Application.Holidays.AddHoliday;

public class AddHolidayCommandHandler : IRequestHandler<AddHolidayCommand, Guid>
{
    private readonly IHolidayRepository _holidayRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public AddHolidayCommandHandler(IHolidayRepository holidayRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _holidayRepository = holidayRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddHolidayCommand request, CancellationToken cancellationToken)
    {
        var holiday = Holiday.Create(_tenantContext.TenantId, request.Date, request.Name);

        await _holidayRepository.Add(holiday, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return holiday.Id;
    }
}
