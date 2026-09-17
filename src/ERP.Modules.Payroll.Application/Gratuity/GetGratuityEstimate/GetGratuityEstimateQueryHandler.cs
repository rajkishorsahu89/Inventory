using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Application.GratuityCalculation;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.Payroll.Domain.SalaryStructures;
using MediatR;

namespace ERP.Modules.Payroll.Application.Gratuity.GetGratuityEstimate;

// Composes HR (DateOfJoining) + Payroll's own SalaryStructure (last drawn Basic)
// + Benefits' IGratuityCalculationService — the same three-module shape
// RunPayrollCommandHandler already uses for PF/ESI/Tax, just as a lightweight
// single-employee read instead of a full run.
public class GetGratuityEstimateQueryHandler : IRequestHandler<GetGratuityEstimateQuery, GratuityEstimateDto>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IGratuityCalculationService _gratuityCalculationService;

    public GetGratuityEstimateQueryHandler(
        IEmployeeReadService employeeReadService,
        ISalaryStructureRepository salaryStructureRepository,
        IGratuityCalculationService gratuityCalculationService)
    {
        _employeeReadService = employeeReadService;
        _salaryStructureRepository = salaryStructureRepository;
        _gratuityCalculationService = gratuityCalculationService;
    }

    public async Task<GratuityEstimateDto> Handle(GetGratuityEstimateQuery request, CancellationToken cancellationToken)
    {
        var employee = await _employeeReadService.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        var structure = await _salaryStructureRepository.GetCurrentByEmployeeId(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("This employee has no salary structure configured.");

        var result = await _gratuityCalculationService.Calculate(
            structure.Basic, employee.DateOfJoining, request.AsOfDate, cancellationToken);

        return new GratuityEstimateDto(
            request.EmployeeId, employee.DateOfJoining, request.AsOfDate, structure.Basic,
            result.CompletedYears, result.Eligible, result.Amount);
    }
}
