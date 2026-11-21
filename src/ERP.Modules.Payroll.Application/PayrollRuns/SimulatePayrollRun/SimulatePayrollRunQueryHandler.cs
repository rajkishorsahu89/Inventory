using ERP.BuildingBlocks.MultiTenancy;
using ERP.BuildingBlocks.Time;
using ERP.Modules.Benefits.Application.EsiCalculation;
using ERP.Modules.Benefits.Application.GratuityCalculation;
using ERP.Modules.Benefits.Application.PfCalculation;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Leave.GetLeaveBalance;
using ERP.Modules.Payroll.Domain.Bonuses;
using ERP.Modules.Payroll.Domain.Loans;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using ERP.Modules.Payroll.Domain.Reimbursements;
using ERP.Modules.Payroll.Domain.SalaryStructures;
using ERP.Modules.Tax.Application.ProfessionalTaxCalculation;
using ERP.Modules.Tax.Application.TaxCalculation;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.SimulatePayrollRun;

// Runs the full payroll calculation without persisting anything.
// Side effects are skipped: loans/bonuses/claims are queried for their amounts
// but their MarkPaid()/RecordRepayment() methods are never called.
public class SimulatePayrollRunQueryHandler : IRequestHandler<SimulatePayrollRunQuery, IReadOnlyList<PayrollSimulationItemDto>>
{
    private readonly IAttendanceReadService _attendanceReadService;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IPfCalculationService _pfCalculationService;
    private readonly IEsiCalculationService _esiCalculationService;
    private readonly ITaxCalculationService _taxCalculationService;
    private readonly IProfessionalTaxCalculationService _professionalTaxCalculationService;
    private readonly IGratuityCalculationService _gratuityCalculationService;
    private readonly IPayrollRunRepository _payrollRunRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly IBonusRepository _bonusRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IMediator _mediator;

    public SimulatePayrollRunQueryHandler(
        IAttendanceReadService attendanceReadService,
        IEmployeeReadService employeeReadService,
        ISalaryStructureRepository salaryStructureRepository,
        IPfCalculationService pfCalculationService,
        IEsiCalculationService esiCalculationService,
        ITaxCalculationService taxCalculationService,
        IProfessionalTaxCalculationService professionalTaxCalculationService,
        IGratuityCalculationService gratuityCalculationService,
        IPayrollRunRepository payrollRunRepository,
        ILoanRepository loanRepository,
        IReimbursementClaimRepository claimRepository,
        IBonusRepository bonusRepository,
        ITenantContext tenantContext,
        IMediator mediator)
    {
        _attendanceReadService = attendanceReadService;
        _employeeReadService = employeeReadService;
        _salaryStructureRepository = salaryStructureRepository;
        _pfCalculationService = pfCalculationService;
        _esiCalculationService = esiCalculationService;
        _taxCalculationService = taxCalculationService;
        _professionalTaxCalculationService = professionalTaxCalculationService;
        _gratuityCalculationService = gratuityCalculationService;
        _payrollRunRepository = payrollRunRepository;
        _loanRepository = loanRepository;
        _claimRepository = claimRepository;
        _bonusRepository = bonusRepository;
        _tenantContext = tenantContext;
        _mediator = mediator;
    }

    public async Task<IReadOnlyList<PayrollSimulationItemDto>> Handle(
        SimulatePayrollRunQuery request, CancellationToken cancellationToken)
    {
        var employees = await _employeeReadService.GetAll(cancellationToken);
        var targetEmployees = request.EmployeeIds is { Count: > 0 }
            ? employees.Where(e => request.EmployeeIds.Contains(e.Id)).ToList()
            : employees.Where(e => e.Status == "Active").ToList();

        var activeLoansByEmployeeId = (await _loanRepository.GetActiveByEmployeeIds(
                targetEmployees.Select(e => e.Id).ToList(), cancellationToken))
            .ToDictionary(l => l.EmployeeId);

        var unpaidClaimsByEmployeeId = (await _claimRepository.GetApprovedUnpaidByEmployeeIds(
                targetEmployees.Select(e => e.Id).ToList(), cancellationToken))
            .GroupBy(c => c.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var unpaidBonusesByEmployeeId = (await _bonusRepository.GetUnpaidByEmployeeIds(
                targetEmployees.Select(e => e.Id).ToList(), cancellationToken))
            .GroupBy(b => b.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var payPeriodFrom = new DateOnly(request.PayPeriodYear, request.PayPeriodMonth, 1);
        var payPeriodTo = payPeriodFrom.AddMonths(1).AddDays(-1);
        var workingDaysInMonth = Enumerable.Range(0, payPeriodTo.DayNumber - payPeriodFrom.DayNumber + 1)
            .Select(d => payPeriodFrom.AddDays(d))
            .Count(d => d.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday);

        var attendanceByEmployeeId = new Dictionary<Guid, HashSet<DateOnly>>();
        foreach (var emp in targetEmployees)
        {
            var records = await _attendanceReadService.GetForEmployee(emp.Id, cancellationToken);
            attendanceByEmployeeId[emp.Id] = records
                .Where(r => r.Date >= payPeriodFrom && r.Date <= payPeriodTo)
                .Select(r => r.Date)
                .ToHashSet();
        }

        var financialYearStartYear = FinancialYear.StartYearFor(request.PayPeriodMonth, request.PayPeriodYear);
        var ytdTotalsByEmployeeId = (await _payrollRunRepository.GetCompletedItemTotalsByEmployeeIds(
                targetEmployees.Select(e => e.Id).ToList(), financialYearStartYear, cancellationToken))
            .ToDictionary(t => t.EmployeeId);

        var results = new List<PayrollSimulationItemDto>();

        foreach (var employee in targetEmployees)
        {
            var structure = await _salaryStructureRepository.GetCurrentByEmployeeId(employee.Id, cancellationToken);
            if (structure is null)
                continue;

            var pf = await _pfCalculationService.Calculate(employee.Id, structure.Basic, cancellationToken, structure.EmployerPfRatePct);
            var esi = await _esiCalculationService.Calculate(employee.Id, structure.Gross, cancellationToken);

            decimal bonusAmount = unpaidBonusesByEmployeeId.TryGetValue(employee.Id, out var bonuses)
                ? bonuses.Sum(b => b.Amount)
                : 0;

            var recurringMonthlyTaxableIncome = structure.Gross - pf.EmployeeContribution;
            var taxableIncome = structure.Gross + bonusAmount - pf.EmployeeContribution;

            ytdTotalsByEmployeeId.TryGetValue(employee.Id, out var ytd);
            var ytdTaxableIncome = ytd is null ? 0 : ytd.GrossPay + ytd.BonusAmount - ytd.PfEmployeeContribution;
            var ytdTaxDeducted = ytd?.TaxDeducted ?? 0;

            var annualEmployeePf = pf.EmployeeContribution * 12;
            var annualNpsEmployer = structure.NpsEmployerContribution * 12;
            var tax = await _taxCalculationService.Calculate(
                employee.Id, taxableIncome, recurringMonthlyTaxableIncome, ytdTaxableIncome, ytdTaxDeducted,
                structure.Basic * 12, structure.Hra * 12,
                request.PayPeriodMonth, request.PayPeriodYear, cancellationToken,
                annualEmployeePf, annualNpsEmployer);

            var professionalTax = await _professionalTaxCalculationService.Calculate(
                employee.Id, employee.State, structure.Gross, cancellationToken);

            decimal gratuityAmount = 0;
            decimal leaveEncashmentAmount = 0;
            if (request.RunType == PayrollRunType.FinalSettlement)
            {
                var asOfDate = payPeriodTo;
                var gratuity = await _gratuityCalculationService.Calculate(structure.Basic, employee.DateOfJoining, asOfDate, cancellationToken);
                gratuityAmount = gratuity.Amount;

                var leaveBalance = await _mediator.Send(new GetLeaveBalanceQuery(employee.Id, asOfDate.Year), cancellationToken);
                var earnedRemaining = leaveBalance.SingleOrDefault(b => b.LeaveType == "Earned")?.Remaining ?? 0;
                leaveEncashmentAmount = Math.Round(earnedRemaining * structure.Basic / 26m, 2);
            }

            decimal loanDeduction = 0;
            if (activeLoansByEmployeeId.TryGetValue(employee.Id, out var loan))
            {
                var affordable = structure.Gross + bonusAmount - pf.EmployeeContribution - esi.EmployeeContribution
                    - tax.TaxAmount - professionalTax.Amount + gratuityAmount + leaveEncashmentAmount;
                var emiCeiling = request.RunType == PayrollRunType.FinalSettlement ? loan.OutstandingBalance : loan.MonthlyEmi;
                loanDeduction = Math.Max(0, Math.Min(emiCeiling, Math.Min(loan.OutstandingBalance, affordable)));
            }

            int lopDays = 0;
            decimal lopDeduction = 0;
            if (request.RunType == PayrollRunType.Regular
                && attendanceByEmployeeId.TryGetValue(employee.Id, out var presentDates))
            {
                lopDays = Math.Max(0, workingDaysInMonth - presentDates.Count);
                if (lopDays > 0)
                    lopDeduction = Math.Round(structure.Basic / 26m * lopDays, 2);
            }

            decimal reimbursementAmount = unpaidClaimsByEmployeeId.TryGetValue(employee.Id, out var claims)
                ? claims.Sum(c => c.Amount)
                : 0;

            var netPay = structure.Gross + bonusAmount - pf.EmployeeContribution - esi.EmployeeContribution
                - tax.TaxAmount - professionalTax.Amount - loanDeduction - lopDeduction
                + reimbursementAmount + gratuityAmount + leaveEncashmentAmount;

            results.Add(new PayrollSimulationItemDto(
                employee.Id,
                $"{employee.FirstName} {employee.LastName}",
                structure.Gross,
                pf.EmployeeContribution,
                esi.EmployeeContribution,
                tax.TaxAmount,
                professionalTax.Amount,
                loanDeduction,
                reimbursementAmount,
                bonusAmount,
                lopDeduction,
                lopDays,
                gratuityAmount,
                leaveEncashmentAmount,
                Math.Round(netPay, 2)));
        }

        return results;
    }
}
