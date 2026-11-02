using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.GetLopEntries;

public class GetLopEntriesQueryHandler : IRequestHandler<GetLopEntriesQuery, IReadOnlyList<LopEntryDto>>
{
    private readonly ILopEntryReadService _readService;

    public GetLopEntriesQueryHandler(ILopEntryReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<LopEntryDto>> Handle(GetLopEntriesQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(request.Month, request.Year, cancellationToken);
}
