using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.GetAllWindows;

public class GetAllWindowsQueryHandler : IRequestHandler<GetAllWindowsQuery, IReadOnlyList<TaxDeclarationWindowDto>>
{
    private readonly ITaxDeclarationWindowReadService _readService;

    public GetAllWindowsQueryHandler(ITaxDeclarationWindowReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<TaxDeclarationWindowDto>> Handle(GetAllWindowsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
