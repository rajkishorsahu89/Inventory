using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.GetDeclarationForEmployee;

public record GetDeclarationForEmployeeQuery(Guid EmployeeId, int FinancialYearStartYear) : IRequest<EmployeeTaxDeclarationDto?>;
