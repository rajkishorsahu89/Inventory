using ERP.BuildingBlocks.Domain;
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
        // A raise/revision is a new row, not an edit — but two rows effective on
        // the exact same date for the same employee would make "current" ambiguous.
        if (await _repository.ExistsForEmployeeAndDate(request.EmployeeId, request.EffectiveFrom, cancellationToken))
            throw new DomainException("A salary structure already exists for this employee effective on this date.");

        var structure = SalaryStructure.Create(
            _tenantContext.TenantId,
            request.EmployeeId,
            request.Basic,
            request.Hra,
            request.SpecialAllowance,
            request.EffectiveFrom,
            request.LtaAllowance,
            request.MobileAllowance,
            request.PetrolAllowance,
            request.DriverAllowance,
            request.ProfessionalImprovementAllowance,
            request.InternetAllowance,
            request.MealAllowance);

        await _repository.Add(structure, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return structure.Id;
    }
}
