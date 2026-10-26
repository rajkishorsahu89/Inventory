using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.EmployeeNominations;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Nominations;

public class UpdateNominationCommandHandler : IRequestHandler<UpdateNominationCommand>
{
    private readonly IEmployeeNominationRepository _nominationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateNominationCommandHandler(IEmployeeNominationRepository nominationRepository, IUnitOfWork unitOfWork)
    {
        _nominationRepository = nominationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateNominationCommand request, CancellationToken cancellationToken)
    {
        var nomination = await _nominationRepository.GetById(request.NominationId, cancellationToken)
            ?? throw new DomainException("Nomination not found.");

        nomination.Update(request.Name, request.Relationship, request.SharePercentage, request.NominationType, request.DateOfBirth);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
