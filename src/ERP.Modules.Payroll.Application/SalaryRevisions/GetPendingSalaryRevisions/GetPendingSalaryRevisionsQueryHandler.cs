using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.GetPendingSalaryRevisions;

public class GetPendingSalaryRevisionsQueryHandler : IRequestHandler<GetPendingSalaryRevisionsQuery, IReadOnlyList<SalaryRevisionRequestDto>>
{
    private readonly ISalaryRevisionRequestReadService _readService;

    public GetPendingSalaryRevisionsQueryHandler(ISalaryRevisionRequestReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<SalaryRevisionRequestDto>> Handle(GetPendingSalaryRevisionsQuery request, CancellationToken cancellationToken)
        => _readService.GetPending(cancellationToken);
}
