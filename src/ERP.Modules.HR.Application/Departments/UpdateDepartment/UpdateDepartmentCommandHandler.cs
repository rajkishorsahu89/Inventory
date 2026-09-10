using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Departments;
using MediatR;

namespace ERP.Modules.HR.Application.Departments.UpdateDepartment;

public class UpdateDepartmentCommandHandler : IRequestHandler<UpdateDepartmentCommand>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateDepartmentCommandHandler(IDepartmentRepository departmentRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _departmentRepository = departmentRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetById(request.DepartmentId, cancellationToken)
            ?? throw new DomainException("Department not found.");

        if (await _departmentRepository.ExistsByName(_tenantContext.TenantId, request.Name, request.DepartmentId, cancellationToken))
            throw new DomainException($"A department named '{request.Name}' already exists.");

        department.Rename(request.Name);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
