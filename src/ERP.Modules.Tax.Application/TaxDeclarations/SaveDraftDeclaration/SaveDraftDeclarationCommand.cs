using ERP.Modules.Tax.Domain.TaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.SaveDraftDeclaration;

public record SaveDraftDeclarationCommand(
    Guid EmployeeId,
    int FinancialYearStartYear,
    decimal RentPaidAnnual,
    bool IsMetroCity,
    decimal PpfAmount,
    decimal ElssAmount,
    decimal LifeInsurancePremiumAmount,
    decimal HomeLoanPrincipalAmount,
    decimal TuitionFeesAmount,
    decimal OtherSection80CAmount,
    decimal Section80DSelfAndFamily,
    decimal Section80DParents,
    TaxRegime Regime,
    decimal HomeLoanInterestAmount = 0,
    decimal NpsContributionAmount = 0,
    decimal EducationLoanInterestAmount = 0,
    decimal Donation80GAmount = 0) : IRequest<Guid>;
