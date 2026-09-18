using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Application.Branches;
using ERP.Modules.HR.Application.Departments;
using ERP.Modules.HR.Application.Designations;
using ERP.Modules.HR.Application.Employees.CreateEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.ImportEmployees;

// Reuses CreateEmployeeCommand row-by-row via IMediator rather than duplicating
// Employee.Create + the job-history/onboarding-task seeding CreateEmployeeCommandHandler
// already does — an imported employee gets exactly the same default onboarding
// tasks and job-history entry a manually-created one does, not a parallel,
// easy-to-drift path. One bad row is skipped and recorded, not fatal to the
// whole file — a 500-row import shouldn't die on row 12's typo.
public class ImportEmployeesCommandHandler : IRequestHandler<ImportEmployeesCommand, ImportEmployeesResult>
{
    private readonly IMediator _mediator;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IDepartmentReadService _departmentReadService;
    private readonly IDesignationReadService _designationReadService;
    private readonly IBranchReadService _branchReadService;

    public ImportEmployeesCommandHandler(
        IMediator mediator, IEmployeeReadService employeeReadService, IDepartmentReadService departmentReadService,
        IDesignationReadService designationReadService, IBranchReadService branchReadService)
    {
        _mediator = mediator;
        _employeeReadService = employeeReadService;
        _departmentReadService = departmentReadService;
        _designationReadService = designationReadService;
        _branchReadService = branchReadService;
    }

    public async Task<ImportEmployeesResult> Handle(ImportEmployeesCommand request, CancellationToken cancellationToken)
    {
        var (parsedRows, errors) = EmployeeCsvParser.Parse(request.CsvContent);
        var totalRows = parsedRows.Count + errors.Count;
        if (parsedRows.Count == 0)
            return new ImportEmployeesResult(totalRows, 0, errors);

        var departments = (await _departmentReadService.GetAll(cancellationToken)).ToDictionary(d => d.Name, d => d.Id, StringComparer.OrdinalIgnoreCase);
        var designations = (await _designationReadService.GetAll(cancellationToken)).ToDictionary(d => d.Name, d => d.Id, StringComparer.OrdinalIgnoreCase);
        var branches = (await _branchReadService.GetAll(cancellationToken)).ToDictionary(b => b.Name, b => b.Id, StringComparer.OrdinalIgnoreCase);

        // Seeded with existing emails so a CSV row can't collide with someone
        // already in the org, then grown as the file is processed so two rows in
        // the same file with the same email don't both slip through.
        var knownEmails = new HashSet<string>(
            (await _employeeReadService.GetAll(cancellationToken)).Select(e => e.Email), StringComparer.OrdinalIgnoreCase);

        var successCount = 0;
        foreach (var (rowNumber, row) in parsedRows)
        {
            if (!knownEmails.Add(row.Email))
            {
                errors.Add(new ImportRowError(rowNumber, row.Email, "An employee with this email already exists, or this email is duplicated earlier in the file."));
                continue;
            }

            var departmentId = row.DepartmentName is not null && departments.TryGetValue(row.DepartmentName, out var deptId) ? deptId : (Guid?)null;
            var designationId = row.DesignationName is not null && designations.TryGetValue(row.DesignationName, out var desigId) ? desigId : (Guid?)null;
            var branchId = row.BranchName is not null && branches.TryGetValue(row.BranchName, out var brId) ? brId : (Guid?)null;

            try
            {
                await _mediator.Send(
                    new CreateEmployeeCommand(row.FirstName, row.LastName, row.Email, row.DateOfJoining, departmentId, designationId, branchId, null),
                    cancellationToken);
                successCount++;
            }
            catch (DomainException ex)
            {
                errors.Add(new ImportRowError(rowNumber, row.Email, ex.Message));
            }
        }

        return new ImportEmployeesResult(totalRows, successCount, errors);
    }
}
