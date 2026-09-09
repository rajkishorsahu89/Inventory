using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.SalaryStructures;
using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryStructures.SetSalaryStructure;

public class SetSalaryStructureCommandHandler : IRequestHandler<SetSalaryStructureCommand, Guid>
{
    private readonly ISalaryStructureRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SetSalaryStructureCommandHandler(
        ISalaryStructureRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(SetSalaryStructureCommand request, CancellationToken cancellationToken)
    {
        var structure = SalaryStructure.Create(
            _tenantContext.TenantId,
            request.EmployeeId,
            request.Basic,
            request.Hra,
            request.SpecialAllowance,
            request.EffectiveFrom);

        await _repository.Add(structure, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return structure.Id;
    }
}
