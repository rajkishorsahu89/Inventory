using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.GetActiveWindow;

public class GetActiveWindowQueryHandler : IRequestHandler<GetActiveWindowQuery, TaxDeclarationWindowDto?>
{
    private readonly ITaxDeclarationWindowReadService _readService;

    public GetActiveWindowQueryHandler(ITaxDeclarationWindowReadService readService)
    {
        _readService = readService;
    }

    public Task<TaxDeclarationWindowDto?> Handle(GetActiveWindowQuery request, CancellationToken cancellationToken)
        => _readService.GetActiveForFinancialYear(request.FinancialYearStartYear, cancellationToken);
}
