using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.PfProfiles;
using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.UpdatePfProfile;

public class UpdatePfProfileCommandHandler : IRequestHandler<UpdatePfProfileCommand>
{
    private readonly IEmployeePfProfileRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdatePfProfileCommandHandler(IEmployeePfProfileRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdatePfProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await _repository.GetActiveByEmployeeId(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("No active PF profile found for this employee.");

        profile.Update(request.Uan, request.PensionApplicable, request.VoluntaryPfPercentage);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
