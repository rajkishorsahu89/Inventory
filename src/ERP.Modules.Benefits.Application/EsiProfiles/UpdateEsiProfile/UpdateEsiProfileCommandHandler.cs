using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.EsiProfiles;
using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.UpdateEsiProfile;

public class UpdateEsiProfileCommandHandler : IRequestHandler<UpdateEsiProfileCommand>
{
    private readonly IEmployeeEsiProfileRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateEsiProfileCommandHandler(IEmployeeEsiProfileRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateEsiProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await _repository.GetActiveByEmployeeId(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("No active ESI profile found for this employee.");

        profile.Update(request.EsiNumber);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
