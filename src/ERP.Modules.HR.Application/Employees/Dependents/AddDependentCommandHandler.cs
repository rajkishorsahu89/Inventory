using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.EmployeeDependents;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Dependents;

public class AddDependentCommandHandler : IRequestHandler<AddDependentCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeDependentRepository _dependentRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public AddDependentCommandHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeDependentRepository dependentRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _dependentRepository = dependentRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddDependentCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        var dependent = EmployeeDependent.Add(
            _tenantContext.TenantId, request.EmployeeId, request.Name, request.Relationship, request.DateOfBirth, request.Gender);

        await _dependentRepository.Add(dependent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return dependent.Id;
    }
}
