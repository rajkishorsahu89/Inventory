using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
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

namespace ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;

// §2.1's Payroll data flow, made real: Employee -> Salary Structure -> Payroll
// Engine -> Benefits & Retirement -> Tax Engine -> Deductions -> Net Salary. This
// handler IS the "Payroll Engine" step — it's the one place in the codebase that
// calls across all three modules synchronously, because computing one employee's
// net pay genuinely needs PF and tax figures in the same operation, not eventually.
public class RunPayrollCommandHandler : IRequestHandler<RunPayrollCommand, Guid>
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
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMediator _mediator;

    public RunPayrollCommandHandler(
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
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork,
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
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
    }

    public async Task<Guid> Handle(RunPayrollCommand request, CancellationToken cancellationToken)
    {
        // Only Regular runs compete for "the one run for this period" — an
        // off-cycle run (a final settlement, a bonus-only run, etc.) is allowed
        // to coexist alongside it, so this check — and the DB's matching filtered
        // unique index — are skipped entirely for OffCycle.
        if (request.RunType == PayrollRunType.Regular
            && await _payrollRunRepository.ExistsForPeriod(request.PayPeriodMonth, request.PayPeriodYear, cancellationToken))
            throw new DomainException($"A payroll run already exists for {request.PayPeriodMonth}/{request.PayPeriodYear}.");

        if (await _payrollRunRepository.IsLockedForPeriod(request.PayPeriodMonth, request.PayPeriodYear, cancellationToken))
            throw new DomainException($"The pay period {request.PayPeriodMonth}/{request.PayPeriodYear} is locked. Unlock it before starting a new run.");

        var payrollRun = PayrollRun.Start(
            _tenantContext.TenantId, _currentUserContext.UserId, request.PayPeriodMonth, request.PayPeriodYear, request.RunType, request.Reason);

        var employees = await _employeeReadService.GetAll(cancellationToken);
        // A Regular run only ever pays active employees. An off-cycle run scoped
        // to explicit EmployeeIds processes exactly those employees regardless of
        // status — that's what makes it usable for an offboarded employee's final
        // settlement.
        var activeEmployees = request.EmployeeIds is { Count: > 0 }
            ? employees.Where(e => request.EmployeeIds.Contains(e.Id)).ToList()
            : employees.Where(e => e.Status == "Active").ToList();

        // Batched once for the whole run rather than once per employee inside the
        // loop below — same reasoning as everything else in this handler already
        // being a single pass per module, not N calls.
        var activeLoansByEmployeeId = (await _loanRepository.GetActiveByEmployeeIds(
                activeEmployees.Select(e => e.Id).ToList(), cancellationToken))
            .ToDictionary(l => l.EmployeeId);

        var unpaidClaimsByEmployeeId = (await _claimRepository.GetApprovedUnpaidByEmployeeIds(
                activeEmployees.Select(e => e.Id).ToList(), cancellationToken))
            .GroupBy(c => c.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var unpaidBonusesByEmployeeId = (await _bonusRepository.GetUnpaidByEmployeeIds(
                activeEmployees.Select(e => e.Id).ToList(), cancellationToken))
            .GroupBy(b => b.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Attendance for the pay period — used to compute LOP (Loss of Pay) days.
        // Each employee's records for the pay period month are fetched here to avoid
        // N separate calls inside the loop. Working days = all weekdays in the month;
        // absent days = working days with no attendance record at all.
        var payPeriodFrom = new DateOnly(request.PayPeriodYear, request.PayPeriodMonth, 1);
        var payPeriodTo = payPeriodFrom.AddMonths(1).AddDays(-1);
        var workingDaysInMonth = Enumerable.Range(0, payPeriodTo.DayNumber - payPeriodFrom.DayNumber + 1)
            .Select(d => payPeriodFrom.AddDays(d))
            .Count(d => d.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday);

        var attendanceByEmployeeId = new Dictionary<Guid, HashSet<DateOnly>>();
        foreach (var emp in activeEmployees)
        {
            var records = await _attendanceReadService.GetForEmployee(emp.Id, cancellationToken);
            var presentDates = records
                .Where(r => r.Date >= payPeriodFrom && r.Date <= payPeriodTo)
                .Select(r => r.Date)
                .ToHashSet();
            attendanceByEmployeeId[emp.Id] = presentDates;
        }

        // Annualized TDS (see TaxCalculationService) needs each employee's actuals
        // from earlier Completed runs in the same financial year — batched once for
        // the whole run, same reasoning as the loan/claim/bonus dictionaries above.
        var financialYearStartYear = FinancialYear.StartYearFor(request.PayPeriodMonth, request.PayPeriodYear);
        var ytdTotalsByEmployeeId = (await _payrollRunRepository.GetCompletedItemTotalsByEmployeeIds(
                activeEmployees.Select(e => e.Id).ToList(), financialYearStartYear, cancellationToken))
            .ToDictionary(t => t.EmployeeId);

        foreach (var employee in activeEmployees)
        {
            // No salary structure configured yet — skip rather than fail the whole
            // run for one unconfigured employee (matches how real payroll runs only
            // process employees who've actually been set up for it).
            var structure = await _salaryStructureRepository.GetCurrentByEmployeeId(employee.Id, cancellationToken);
            if (structure is null)
                continue;

            var pf = await _pfCalculationService.Calculate(employee.Id, structure.Basic, cancellationToken, structure.EmployerPfRatePct);

            // Computed on Gross (ESI's own wage definition), not Basic like PF.
            // Not folded into taxable income anywhere below — ESI is a welfare-fund
            // deduction, not an Income-Tax-Act exempt component, unlike PF's
            // employee contribution which this codebase already treats as pre-tax.
            var esi = await _esiCalculationService.Calculate(employee.Id, structure.Gross, cancellationToken);

            // Taxable and earnings — folded into taxable income (and, below, the
            // loan-affordability ceiling) before tax is computed, unlike the
            // reimbursement below which is neither.
            decimal bonusAmount = 0;
            if (unpaidBonusesByEmployeeId.TryGetValue(employee.Id, out var bonuses))
            {
                foreach (var bonus in bonuses)
                {
                    bonus.MarkPaid(payrollRun.Id);
                    bonusAmount += bonus.Amount;
                }
            }

            // "Recurring" excludes bonus deliberately — it's the baseline used to
            // project the FY's still-to-come months, and a one-off bonus this month
            // must not be assumed to repeat every remaining month (see
            // TaxCalculationService). "taxableIncome" below is this month's actual,
            // bonus included, used for both this month's own liability and next
            // month's YTD-so-far figure.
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

            // Gross-wage-based like ESI, no annualization — flat monthly amount
            // per the employee's state, zero if they have none set.
            var professionalTax = await _professionalTaxCalculationService.Calculate(
                employee.Id, employee.State, structure.Gross, cancellationToken);

            // Final-settlement-only — zero on every ordinary run. Gratuity reuses
            // the standalone calculation service directly (no repository of its
            // own); leave encashment reuses the existing GetLeaveBalanceQuery
            // rather than reimplementing entitlement/holiday-exclusion math here
            // (that logic lives in HR.Domain, which this module must never reach
            // into directly) — only Earned leave is encashable, at Basic/26 per day,
            // same divisor GratuityCalculationService already uses.
            decimal gratuityAmount = 0;
            decimal leaveEncashmentAmount = 0;
            if (request.RunType == PayrollRunType.FinalSettlement)
            {
                var asOfDate = request.AsOfDate!.Value;

                var gratuity = await _gratuityCalculationService.Calculate(structure.Basic, employee.DateOfJoining, asOfDate, cancellationToken);
                gratuityAmount = gratuity.Amount;

                var leaveBalance = await _mediator.Send(new GetLeaveBalanceQuery(employee.Id, asOfDate.Year), cancellationToken);
                var earnedRemaining = leaveBalance.SingleOrDefault(b => b.LeaveType == "Earned")?.Remaining ?? 0;
                leaveEncashmentAmount = Math.Round(earnedRemaining * structure.Basic / 26m, 2);
            }

            // A scheduled EMI larger than what's left after PF and tax is capped,
            // not refused — the loan just takes longer to close rather than
            // blocking this employee's entire payslip for one period. The bonus
            // (earnings) is included in what's affordable; the reimbursement
            // below (a refund, not earnings) deliberately is not. A
            // FinalSettlement run drops the MonthlyEmi cap entirely (this is the
            // one chance to recover the balance) and folds gratuity/leave
            // encashment into what's available to recover it from — this is exit
            // money paid out in the same run, reasonable to net a loan against;
            // any amount still unrecoverable after that stays outstanding, not
            // written off.
            decimal loanDeduction = 0;
            Guid? loanId = null;
            if (activeLoansByEmployeeId.TryGetValue(employee.Id, out var loan))
            {
                var affordable = structure.Gross + bonusAmount - pf.EmployeeContribution - esi.EmployeeContribution
                    - tax.TaxAmount - professionalTax.Amount + gratuityAmount + leaveEncashmentAmount;
                var emiCeiling = request.RunType == PayrollRunType.FinalSettlement ? loan.OutstandingBalance : loan.MonthlyEmi;
                loanDeduction = Math.Max(0, Math.Min(emiCeiling, Math.Min(loan.OutstandingBalance, affordable)));
                if (loanDeduction > 0)
                {
                    loan.RecordRepayment(loanDeduction);
                    loanId = loan.Id;
                }
            }

            // Loss of Pay — absent working days × (Basic / 26). Only applicable on
            // Regular runs; an off-cycle or final-settlement run is for specific
            // payouts and shouldn't silently dock a day rate on top of that.
            int lopDays = 0;
            decimal lopDeduction = 0;
            if (request.RunType == PayrollRunType.Regular
                && attendanceByEmployeeId.TryGetValue(employee.Id, out var presentDates))
            {
                lopDays = Math.Max(0, workingDaysInMonth - presentDates.Count);
                if (lopDays > 0)
                    lopDeduction = Math.Round(structure.Basic / 26m * lopDays, 2);
            }

            // Non-taxable — a refund of the employee's own money, so it's added
            // after tax rather than folded into taxableIncome, and deliberately
            // excluded from the loan-affordability ceiling above.
            decimal reimbursementAmount = 0;
            if (unpaidClaimsByEmployeeId.TryGetValue(employee.Id, out var claims))
            {
                foreach (var claim in claims)
                {
                    claim.MarkPaid(payrollRun.Id);
                    reimbursementAmount += claim.Amount;
                }
            }

            payrollRun.AddItem(new PayrollItemInput
            {
                EmployeeId = employee.Id,
                Basic = structure.Basic,
                Hra = structure.Hra,
                SpecialAllowance = structure.SpecialAllowance,
                LtaAllowance = structure.LtaAllowance,
                MobileAllowance = structure.MobileAllowance,
                PetrolAllowance = structure.PetrolAllowance,
                DriverAllowance = structure.DriverAllowance,
                ProfessionalImprovementAllowance = structure.ProfessionalImprovementAllowance,
                InternetAllowance = structure.InternetAllowance,
                MealAllowance = structure.MealAllowance,
                GrossPay = structure.Gross,
                PfWage = pf.PfWage,
                PfEmployeeContribution = pf.EmployeeContribution,
                PfEmployerContribution = pf.EmployerContribution,
                PensionContribution = pf.PensionContribution,
                EdliContribution = pf.EdliContribution,
                EsiEmployeeDeduction = esi.EmployeeContribution,
                EsiEmployerContribution = esi.EmployerContribution,
                TaxDeducted = tax.TaxAmount,
                ProfessionalTaxDeducted = professionalTax.Amount,
                LoanDeduction = loanDeduction,
                LoanId = loanId,
                ReimbursementAmount = reimbursementAmount,
                BonusAmount = bonusAmount,
                GratuityAmount = gratuityAmount,
                LeaveEncashmentAmount = leaveEncashmentAmount,
                LopDays = lopDays,
                LopDeduction = lopDeduction
            });
        }

        // Left in Draft — an admin reviews the computed items and explicitly
        // approves the run (see ApprovePayrollRunCommand) before it's final.
        await _payrollRunRepository.Add(payrollRun, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return payrollRun.Id;
    }
}
