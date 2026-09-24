using ERP.Modules.Benefits.Application.GratuityCalculation;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.Payroll.Domain.SalaryStructures;
using MediatR;

namespace ERP.Modules.Payroll.Application.Gratuity.GetGratuityEstimates;

// Org-wide view of the same estimate GetGratuityEstimateQueryHandler computes for
// one employee — fans out across every active employee with a salary structure,
// same "fan a per-employee query out across the org" shape
// LeaveLiabilityCsvBuilder already uses for leave balances. Employees with no
// salary structure yet are silently skipped (nothing to estimate from) rather than
// erroring the whole list, since this is a liability overview, not a per-employee
// action.
public class GetGratuityEstimatesQueryHandler : IRequestHandler<GetGratuityEstimatesQuery, IReadOnlyList<GratuityEstimateSummaryDto>>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IGratuityCalculationService _gratuityCalculationService;

    public GetGratuityEstimatesQueryHandler(
        IEmployeeReadService employeeReadService, ISalaryStructureRepository salaryStructureRepository, IGratuityCalculationService gratuityCalculationService)
    {
        _employeeReadService = employeeReadService;
        _salaryStructureRepository = salaryStructureRepository;
        _gratuityCalculationService = gratuityCalculationService;
    }

    public async Task<IReadOnlyList<GratuityEstimateSummaryDto>> Handle(GetGratuityEstimatesQuery request, CancellationToken cancellationToken)
    {
        var employees = await _employeeReadService.GetAll(cancellationToken);
        var results = new List<GratuityEstimateSummaryDto>();

        foreach (var employee in employees.Where(e => e.Status == "Active"))
        {
            var structure = await _salaryStructureRepository.GetCurrentByEmployeeId(employee.Id, cancellationToken);
            if (structure is null) continue;

            var result = await _gratuityCalculationService.Calculate(structure.Basic, employee.DateOfJoining, request.AsOfDate, cancellationToken);

            results.Add(new GratuityEstimateSummaryDto(
                employee.Id, $"{employee.FirstName} {employee.LastName}", employee.DateOfJoining, structure.Basic,
                result.CompletedYears, result.Eligible, result.Amount));
        }

        return results.OrderByDescending(r => r.Amount).ToList();
    }
}
