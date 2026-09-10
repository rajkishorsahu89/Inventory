using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Holidays;
using MediatR;

namespace ERP.Modules.HR.Application.Holidays.UpdateHoliday;

public class UpdateHolidayCommandHandler : IRequestHandler<UpdateHolidayCommand>
{
    private readonly IHolidayRepository _holidayRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateHolidayCommandHandler(IHolidayRepository holidayRepository, IUnitOfWork unitOfWork)
    {
        _holidayRepository = holidayRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateHolidayCommand request, CancellationToken cancellationToken)
    {
        var holiday = await _holidayRepository.GetById(request.HolidayId, cancellationToken)
            ?? throw new DomainException("Holiday not found.");

        holiday.Update(request.Date, request.Name);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
