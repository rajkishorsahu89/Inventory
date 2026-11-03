using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.SaveDraftDeclaration;

public class SaveDraftDeclarationCommandHandler : IRequestHandler<SaveDraftDeclarationCommand, Guid>
{
    private readonly IEmployeeTaxDeclarationRepository _declarationRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SaveDraftDeclarationCommandHandler(
        IEmployeeTaxDeclarationRepository declarationRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _declarationRepository = declarationRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(SaveDraftDeclarationCommand request, CancellationToken cancellationToken)
    {
        var existing = await _declarationRepository.GetForEmployeeAndFinancialYear(
            request.EmployeeId, request.FinancialYearStartYear, cancellationToken);

        if (existing is not null && existing.Status != TaxDeclarationStatus.Draft)
            throw new DomainException($"Cannot overwrite a {existing.Status.ToString().ToLowerInvariant()} declaration with a draft.");

        if (existing is null)
        {
            var draft = EmployeeTaxDeclaration.SaveDraft(
                _tenantContext.TenantId, request.EmployeeId, request.FinancialYearStartYear,
                request.RentPaidAnnual, request.IsMetroCity,
                request.PpfAmount, request.ElssAmount, request.LifeInsurancePremiumAmount, request.HomeLoanPrincipalAmount,
                request.TuitionFeesAmount, request.OtherSection80CAmount,
                request.Section80DSelfAndFamily, request.Section80DParents, request.Regime,
                request.HomeLoanInterestAmount, request.NpsContributionAmount,
                request.EducationLoanInterestAmount, request.Donation80GAmount);
            await _declarationRepository.Add(draft, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return draft.Id;
        }

        existing.UpdateDraft(
            request.RentPaidAnnual, request.IsMetroCity,
            request.PpfAmount, request.ElssAmount, request.LifeInsurancePremiumAmount, request.HomeLoanPrincipalAmount,
            request.TuitionFeesAmount, request.OtherSection80CAmount,
            request.Section80DSelfAndFamily, request.Section80DParents, request.Regime,
            request.HomeLoanInterestAmount, request.NpsContributionAmount,
            request.EducationLoanInterestAmount, request.Donation80GAmount);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return existing.Id;
    }
}
