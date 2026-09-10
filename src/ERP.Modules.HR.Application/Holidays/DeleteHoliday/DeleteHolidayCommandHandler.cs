using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Holidays;
using MediatR;

namespace ERP.Modules.HR.Application.Holidays.DeleteHoliday;

public class DeleteHolidayCommandHandler : IRequestHandler<DeleteHolidayCommand>
{
    private readonly IHolidayRepository _holidayRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteHolidayCommandHandler(IHolidayRepository holidayRepository, IUnitOfWork unitOfWork)
    {
        _holidayRepository = holidayRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteHolidayCommand request, CancellationToken cancellationToken)
    {
        var holiday = await _holidayRepository.GetById(request.HolidayId, cancellationToken)
            ?? throw new DomainException("Holiday not found.");

        await _holidayRepository.Remove(holiday, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
