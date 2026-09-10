using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Departments;
using MediatR;

namespace ERP.Modules.HR.Application.Departments.CreateDepartment;

public class CreateDepartmentCommandHandler : IRequestHandler<CreateDepartmentCommand, Guid>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateDepartmentCommandHandler(IDepartmentRepository departmentRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _departmentRepository = departmentRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        // Checked here, not left to the database's unique constraint (§4, same
        // schema still enforces it as a safety net) — a raw constraint violation
        // would surface as an unhandled 500 via DbUpdateException, which
        // ExceptionMiddleware doesn't map, instead of a clean 400.
        if (await _departmentRepository.ExistsByName(_tenantContext.TenantId, request.Name, null, cancellationToken))
            throw new DomainException($"A department named '{request.Name}' already exists.");

        var department = Department.Create(_tenantContext.TenantId, request.Name);

        await _departmentRepository.Add(department, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return department.Id;
    }
}
