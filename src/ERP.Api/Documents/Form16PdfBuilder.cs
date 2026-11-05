using ERP.BuildingBlocks.MultiTenancy;
using ERP.BuildingBlocks.Time;
using ERP.Modules.HR.Application.Employees.GetEmployee;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForFinancialYear;
using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using ERP.Modules.Tax.Application.TaxCalculation;
using ERP.Platform.Organisations;
using MediatR;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

// Cross-module orchestrator, same shape as PayslipPdfBuilder: composes Payroll
// (annual PayrollItem history) + Tax (annual exemption/deduction breakup) + HR
// (employee identity/PAN) + Platform (org name + compliance profile) into one PDF.
public class Form16PdfBuilder
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;
    private readonly IOrganisationComplianceService _organisationComplianceService;
    private readonly ITaxCalculationService _taxCalculationService;

    public Form16PdfBuilder(
        IMediator mediator,
        ITenantContext tenantContext,
        IOrganisationDirectory organisationDirectory,
        IOrganisationComplianceService organisationComplianceService,
        ITaxCalculationService taxCalculationService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
        _organisationComplianceService = organisationComplianceService;
        _taxCalculationService = taxCalculationService;
    }

    public async Task<byte[]?> Build(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
    {
        var employee = await _mediator.Send(new GetEmployeeQuery(employeeId), cancellationToken);
        if (employee is null)
            return null;

        var items = await _mediator.Send(new GetPayrollItemsForFinancialYearQuery(employeeId, financialYearStartYear), cancellationToken);
        if (items.Count == 0)
            return null;

        var annualBasic = items.Sum(i => i.Basic);
        var annualHra = items.Sum(i => i.Hra);
        var annualSpecialAllowance = items.Sum(i => i.SpecialAllowance);
        var annualBonusAmount = items.Sum(i => i.BonusAmount);
        var annualGross = items.Sum(i => i.GrossPay);
        var totalTaxDeposited = items.Sum(i => i.TaxDeducted);
        var annualEmployeePf = items.Sum(i => i.PfEmployeeContribution);
        var structure = await _mediator.Send(new GetSalaryStructureQuery(employeeId), cancellationToken);
        var annualNpsEmployer = structure is not null ? structure.NpsEmployerContribution * 12 : 0;

        var quarterlyTds = items
            .GroupBy(i => FinancialYear.QuarterFor(i.PayPeriodMonth))
            .ToDictionary(g => g.Key, g => g.Sum(i => i.TaxDeducted));
        var quarterlyTdsTable = Enumerable.Range(1, 4)
            .Select(quarter => (Quarter: quarter, TaxDeducted: quarterlyTds.GetValueOrDefault(quarter)))
            .ToList();

        var breakup = await _taxCalculationService.GetAnnualBreakup(
            employeeId, financialYearStartYear, annualGross, annualBasic, annualHra, cancellationToken, annualEmployeePf, annualNpsEmployer);

        var organisationName = await _organisationDirectory.GetName(_tenantContext.TenantId, cancellationToken) ?? "Your organisation";
        var complianceProfile = await _organisationComplianceService.Get(_tenantContext.TenantId, cancellationToken);

        var model = new Form16PdfModel(
            organisationName,
            complianceProfile?.Pan,
            complianceProfile?.Tan,
            complianceProfile?.RegisteredAddress,
            $"{employee.FirstName} {employee.LastName}",
            employee.Pan,
            employee.DesignationName,
            employee.Email,
            financialYearStartYear,
            quarterlyTdsTable,
            annualBasic,
            annualHra,
            annualSpecialAllowance,
            annualBonusAmount,
            breakup.GrossSalary,
            breakup.StandardDeduction,
            breakup.HraExemption,
            breakup.Section80CAmount,
            breakup.Section80DAmount,
            breakup.TaxableIncome,
            breakup.TotalTaxLiability,
            totalTaxDeposited,
            breakup.Regime,
            breakup.PriorEmployerIncome,
            breakup.PriorEmployerTaxDeducted,
            breakup.Surcharge,
            breakup.Section80CCD2Amount);

        return new Form16Document(model).GeneratePdf();
    }
}
