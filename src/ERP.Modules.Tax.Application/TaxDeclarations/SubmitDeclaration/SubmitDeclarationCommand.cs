using ERP.Modules.Tax.Domain.TaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.SubmitDeclaration;

public record SubmitDeclarationCommand(
    Guid EmployeeId,
    int FinancialYearStartYear,
    decimal RentPaidAnnual,
    bool IsMetroCity,
    decimal Section80CAmount,
    decimal Section80DSelfAndFamily,
    decimal Section80DParents,
    TaxRegime Regime) : IRequest<Guid>;
