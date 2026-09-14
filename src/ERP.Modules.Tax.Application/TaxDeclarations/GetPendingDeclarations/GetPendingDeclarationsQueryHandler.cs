using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.GetPendingDeclarations;

public class GetPendingDeclarationsQueryHandler : IRequestHandler<GetPendingDeclarationsQuery, IReadOnlyList<EmployeeTaxDeclarationDto>>
{
    private readonly IEmployeeTaxDeclarationReadService _readService;

    public GetPendingDeclarationsQueryHandler(IEmployeeTaxDeclarationReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EmployeeTaxDeclarationDto>> Handle(GetPendingDeclarationsQuery request, CancellationToken cancellationToken)
        => _readService.GetPending(cancellationToken);
}
