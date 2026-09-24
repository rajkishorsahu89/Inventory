using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.GetSalaryRevision;

public class GetSalaryRevisionQueryHandler : IRequestHandler<GetSalaryRevisionQuery, SalaryRevisionRequestDto?>
{
    private readonly ISalaryRevisionRequestReadService _readService;

    public GetSalaryRevisionQueryHandler(ISalaryRevisionRequestReadService readService)
    {
        _readService = readService;
    }

    public Task<SalaryRevisionRequestDto?> Handle(GetSalaryRevisionQuery request, CancellationToken cancellationToken)
        => _readService.GetById(request.Id, cancellationToken);
}
