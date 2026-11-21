using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.CreateCalibrationSession;

public class CreateCalibrationSessionCommandHandler : IRequestHandler<CreateCalibrationSessionCommand, Guid>
{
    private readonly ICalibrationSessionRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCalibrationSessionCommandHandler(
        ICalibrationSessionRepository repository,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateCalibrationSessionCommand request, CancellationToken cancellationToken)
    {
        var session = CalibrationSession.Create(
            _tenantContext.TenantId,
            request.Title,
            request.PeriodStart,
            request.PeriodEnd,
            _currentUserContext.UserId);

        _repository.Add(session);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return session.Id;
    }
}
