using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;

public class GetPayrollRunQueryHandler : IRequestHandler<GetPayrollRunQuery, PayrollRunDto?>
{
    private readonly IPayrollRunReadService _readService;

    public GetPayrollRunQueryHandler(IPayrollRunReadService readService)
    {
        _readService = readService;
    }

    public Task<PayrollRunDto?> Handle(GetPayrollRunQuery request, CancellationToken cancellationToken)
        => _readService.GetById(request.Id, cancellationToken);
}
