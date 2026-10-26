using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.EmployeeDependents;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Dependents;

public class UpdateDependentCommandHandler : IRequestHandler<UpdateDependentCommand>
{
    private readonly IEmployeeDependentRepository _dependentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateDependentCommandHandler(IEmployeeDependentRepository dependentRepository, IUnitOfWork unitOfWork)
    {
        _dependentRepository = dependentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateDependentCommand request, CancellationToken cancellationToken)
    {
        var dependent = await _dependentRepository.GetById(request.DependentId, cancellationToken)
            ?? throw new DomainException("Dependent not found.");

        dependent.Update(request.Name, request.Relationship, request.DateOfBirth, request.Gender);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
