using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.EmployeeNominations;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Nominations;

public class DeleteNominationCommandHandler : IRequestHandler<DeleteNominationCommand>
{
    private readonly IEmployeeNominationRepository _nominationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteNominationCommandHandler(IEmployeeNominationRepository nominationRepository, IUnitOfWork unitOfWork)
    {
        _nominationRepository = nominationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteNominationCommand request, CancellationToken cancellationToken)
    {
        var nomination = await _nominationRepository.GetById(request.NominationId, cancellationToken)
            ?? throw new DomainException("Nomination not found.");

        await _nominationRepository.Delete(nomination, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
