using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryArrears;

public class GetSalaryArrearsQueryHandler : IRequestHandler<GetSalaryArrearsQuery, SalaryArrearsDto>
{
    private readonly IPayrollRunRepository _payrollRunRepository;
    private readonly ISalaryStructureReadService _salaryStructureReadService;

    public GetSalaryArrearsQueryHandler(
        IPayrollRunRepository payrollRunRepository,
        ISalaryStructureReadService salaryStructureReadService)
    {
        _payrollRunRepository = payrollRunRepository;
        _salaryStructureReadService = salaryStructureReadService;
    }

    public async Task<SalaryArrearsDto> Handle(GetSalaryArrearsQuery request, CancellationToken cancellationToken)
    {
        var structure = await _salaryStructureReadService.GetByEmployeeId(request.EmployeeId, cancellationToken);
        var currentGross = structure?.Gross ?? 0m;

        var items = await _payrollRunRepository.GetCompletedItemsForEmployeeSince(
            request.EmployeeId, request.EffectiveFrom.Month, request.EffectiveFrom.Year, cancellationToken);

        var months = items
            .Select(i =>
            {
                var arrears = currentGross - i.GrossPay;
                return new SalaryArrearsMonthDto(i.PayPeriodMonth, i.PayPeriodYear, i.GrossPay, currentGross, arrears);
            })
            .ToList();

        return new SalaryArrearsDto(months.Sum(m => m.Arrears), months);
    }
}
