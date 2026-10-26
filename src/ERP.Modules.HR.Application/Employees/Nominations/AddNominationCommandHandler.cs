using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.EmployeeNominations;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Nominations;

public class AddNominationCommandHandler : IRequestHandler<AddNominationCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeNominationRepository _nominationRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public AddNominationCommandHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeNominationRepository nominationRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _nominationRepository = nominationRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddNominationCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        var nomination = EmployeeNomination.Add(
            _tenantContext.TenantId, request.EmployeeId, request.Name, request.Relationship,
            request.SharePercentage, request.NominationType, request.DateOfBirth);

        await _nominationRepository.Add(nomination, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return nomination.Id;
    }
}
