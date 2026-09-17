using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.SubmitDeclaration;

public class SubmitDeclarationCommandHandler : IRequestHandler<SubmitDeclarationCommand, Guid>
{
    private readonly IEmployeeTaxDeclarationRepository _declarationRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitDeclarationCommandHandler(
        IEmployeeTaxDeclarationRepository declarationRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _declarationRepository = declarationRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(SubmitDeclarationCommand request, CancellationToken cancellationToken)
    {
        var existing = await _declarationRepository.GetForEmployeeAndFinancialYear(
            request.EmployeeId, request.FinancialYearStartYear, cancellationToken);

        // No declaration yet this FY -> first submission. A Rejected one -> amend
        // and resubmit in place (the unique index on (Tenant, Employee, FY) means
        // there's never a second row to create). Submitted/Verified can't be
        // resubmitted — the employee must wait for a decision, or it's already
        // locked in.
        if (existing is null)
        {
            var declaration = EmployeeTaxDeclaration.Submit(
                _tenantContext.TenantId, request.EmployeeId, request.FinancialYearStartYear, request.RentPaidAnnual, request.IsMetroCity,
                request.PpfAmount, request.ElssAmount, request.LifeInsurancePremiumAmount, request.HomeLoanPrincipalAmount,
                request.TuitionFeesAmount, request.OtherSection80CAmount,
                request.Section80DSelfAndFamily, request.Section80DParents, request.Regime);
            await _declarationRepository.Add(declaration, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return declaration.Id;
        }

        if (existing.Status != TaxDeclarationStatus.Rejected)
            throw new DomainException($"This declaration has already been {existing.Status.ToString().ToLowerInvariant()} for this financial year.");

        existing.AmendAndResubmit(
            request.RentPaidAnnual, request.IsMetroCity,
            request.PpfAmount, request.ElssAmount, request.LifeInsurancePremiumAmount, request.HomeLoanPrincipalAmount,
            request.TuitionFeesAmount, request.OtherSection80CAmount,
            request.Section80DSelfAndFamily, request.Section80DParents, request.Regime);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return existing.Id;
    }
}
