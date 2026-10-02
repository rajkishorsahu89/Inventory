using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees.Documents;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.SetPhoto;

public class SetEmployeePhotoCommandHandler : IRequestHandler<SetEmployeePhotoCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeDocumentStorage _storage;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SetEmployeePhotoCommandHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeDocumentStorage storage,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _storage = storage;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SetEmployeePhotoCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        // Delete the old photo from storage if there is one.
        if (employee.PhotoKey is not null)
            await _storage.Delete(employee.PhotoKey, cancellationToken);

        var storageKey = await _storage.Save(
            _tenantContext.TenantId, request.EmployeeId, request.FileExtension, request.Content, cancellationToken);

        employee.SetPhoto(storageKey);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
