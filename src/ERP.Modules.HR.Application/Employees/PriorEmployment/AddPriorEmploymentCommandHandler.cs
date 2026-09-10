using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using MediatR;
using DomainPriorEmployment = ERP.Modules.HR.Domain.PriorEmployments.PriorEmployment;
using IPriorEmploymentRepository = ERP.Modules.HR.Domain.PriorEmployments.IPriorEmploymentRepository;

namespace ERP.Modules.HR.Application.Employees.PriorEmployment;

public class AddPriorEmploymentCommandHandler : IRequestHandler<AddPriorEmploymentCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPriorEmploymentRepository _priorEmploymentRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public AddPriorEmploymentCommandHandler(
        IEmployeeRepository employeeRepository,
        IPriorEmploymentRepository priorEmploymentRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _priorEmploymentRepository = priorEmploymentRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddPriorEmploymentCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        var entry = DomainPriorEmployment.Add(
            _tenantContext.TenantId, request.EmployeeId, request.CompanyName, request.JobTitle, request.StartDate, request.EndDate);

        await _priorEmploymentRepository.Add(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return entry.Id;
    }
}
