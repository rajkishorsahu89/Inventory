using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.RejectDeclaration;

public record RejectDeclarationCommand(Guid DeclarationId, string? Reason) : IRequest;
