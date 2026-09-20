using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.EmployeeCases;
using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.CreateEmployeeCase;

public class CreateEmployeeCaseCommandHandler : IRequestHandler<CreateEmployeeCaseCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeCaseRepository _caseRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateEmployeeCaseCommandHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeCaseRepository caseRepository,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _caseRepository = caseRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateEmployeeCaseCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        var type = Enum.Parse<EmployeeCaseType>(request.Type, ignoreCase: true);
        var employeeCase = EmployeeCase.Create(
            _tenantContext.TenantId, request.EmployeeId, type, request.Description, request.RelatedParty, _currentUserContext.UserId);

        await _caseRepository.Add(employeeCase, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return employeeCase.Id;
    }
}
