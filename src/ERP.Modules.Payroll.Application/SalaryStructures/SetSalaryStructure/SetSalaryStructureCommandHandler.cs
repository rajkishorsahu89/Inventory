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
        // If a structure already exists on the exact same date, replace it (same-day
        // correction). Two rows on different dates are fine; two on the same date
        // would make "current" ambiguous, so the old one is removed first.
        var existing = await _repository.GetByEmployeeAndDate(request.EmployeeId, request.EffectiveFrom, cancellationToken);
        if (existing is not null)
            await _repository.Delete(existing, cancellationToken);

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
            request.MealAllowance,
            request.EmployerPfRatePct,
            request.NpsEmployerContributionPct);

        await _repository.Add(structure, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return structure.Id;
    }
}
