using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.PfProfiles;
using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.OptOutOfPf;

public class OptOutOfPfCommandHandler : IRequestHandler<OptOutOfPfCommand>
{
    private readonly IEmployeePfProfileRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public OptOutOfPfCommandHandler(IEmployeePfProfileRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(OptOutOfPfCommand request, CancellationToken cancellationToken)
    {
        var profile = await _repository.GetActiveByEmployeeId(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("This employee is not currently enrolled in PF.");

        profile.OptOut(DateOnly.FromDateTime(DateTime.UtcNow));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
