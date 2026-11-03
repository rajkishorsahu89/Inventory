using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.UpdateDeclarationWindow;

public record UpdateDeclarationWindowCommand(Guid WindowId, DateTime StartsAt, DateTime EndsAt) : IRequest;
