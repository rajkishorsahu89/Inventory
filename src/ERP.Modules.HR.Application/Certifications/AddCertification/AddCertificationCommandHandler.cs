using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Certifications;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Certifications.AddCertification;

public class AddCertificationCommandHandler : IRequestHandler<AddCertificationCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ICertificationRepository _certificationRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public AddCertificationCommandHandler(
        IEmployeeRepository employeeRepository,
        ICertificationRepository certificationRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _certificationRepository = certificationRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddCertificationCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        var certification = Certification.Add(
            _tenantContext.TenantId, request.EmployeeId, request.Name, request.IssuingOrganization, request.IssuedOn, request.ExpiresOn);

        await _certificationRepository.Add(certification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return certification.Id;
    }
}
