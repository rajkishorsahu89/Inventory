using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.EsiProfiles;
using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.OptOutOfEsi;

public class OptOutOfEsiCommandHandler : IRequestHandler<OptOutOfEsiCommand>
{
    private readonly IEmployeeEsiProfileRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public OptOutOfEsiCommandHandler(IEmployeeEsiProfileRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(OptOutOfEsiCommand request, CancellationToken cancellationToken)
    {
        var profile = await _repository.GetActiveByEmployeeId(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("This employee is not currently enrolled in ESI.");

        profile.OptOut(DateOnly.FromDateTime(DateTime.UtcNow));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
