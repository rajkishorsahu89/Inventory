using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.SubmitDeclaration;

public record SubmitDeclarationCommand(
    Guid EmployeeId, int FinancialYearStartYear, decimal RentPaidAnnual, bool IsMetroCity) : IRequest<Guid>;
