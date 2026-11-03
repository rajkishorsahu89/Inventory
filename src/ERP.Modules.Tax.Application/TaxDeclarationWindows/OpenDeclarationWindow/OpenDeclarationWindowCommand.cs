using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.OpenDeclarationWindow;

public record OpenDeclarationWindowCommand(int FinancialYearStartYear, Guid OpenedByUserId, DateTime StartsAt, DateTime EndsAt) : IRequest<Guid>;
