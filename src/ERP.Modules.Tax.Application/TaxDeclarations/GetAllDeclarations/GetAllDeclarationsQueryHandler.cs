using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.GetAllDeclarations;

public class GetAllDeclarationsQueryHandler : IRequestHandler<GetAllDeclarationsQuery, IReadOnlyList<EmployeeTaxDeclarationDto>>
{
    private readonly IEmployeeTaxDeclarationReadService _readService;

    public GetAllDeclarationsQueryHandler(IEmployeeTaxDeclarationReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EmployeeTaxDeclarationDto>> Handle(GetAllDeclarationsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
