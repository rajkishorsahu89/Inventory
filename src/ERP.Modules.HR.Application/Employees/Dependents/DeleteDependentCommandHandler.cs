using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.EmployeeDependents;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Dependents;

public class DeleteDependentCommandHandler : IRequestHandler<DeleteDependentCommand>
{
    private readonly IEmployeeDependentRepository _dependentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDependentCommandHandler(IEmployeeDependentRepository dependentRepository, IUnitOfWork unitOfWork)
    {
        _dependentRepository = dependentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteDependentCommand request, CancellationToken cancellationToken)
    {
        var dependent = await _dependentRepository.GetById(request.DependentId, cancellationToken)
            ?? throw new DomainException("Dependent not found.");

        await _dependentRepository.Delete(dependent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
