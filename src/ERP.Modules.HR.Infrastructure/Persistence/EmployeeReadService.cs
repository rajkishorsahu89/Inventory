using ERP.Modules.HR.Application.Employees;
using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class EmployeeReadService : IEmployeeReadService
{
    private readonly HrDbContext _db;
    private readonly ICurrentUserBranchScope _branchScope;

    public EmployeeReadService(HrDbContext db, ICurrentUserBranchScope branchScope)
    {
        _db = db;
        _branchScope = branchScope;
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetAll(CancellationToken cancellationToken)
    {
        var query = _db.Employees.AsQueryable();
        if (_branchScope.IsRestricted)
            query = query.Where(e => e.BranchId != null && _branchScope.AllowedBranchIds.Contains(e.BranchId.Value));
        return await Project(query).ToListAsync(cancellationToken);
    }

    public async Task<EmployeeDto?> GetByUserId(Guid userId, CancellationToken cancellationToken)
        => await Project(_db.Employees.Where(e => e.UserId == userId)).SingleOrDefaultAsync(cancellationToken);

    public async Task<EmployeeDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.Employees.Where(e => e.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<EmployeeDto>> GetByManagerId(Guid managerId, CancellationToken cancellationToken)
        => await Project(_db.Employees.Where(e => e.ManagerId == managerId)).ToListAsync(cancellationToken);

    public async Task<Guid?> GetUserId(Guid employeeId, CancellationToken cancellationToken)
        => await _db.Employees.AsNoTracking().Where(e => e.Id == employeeId).Select(e => e.UserId).SingleOrDefaultAsync(cancellationToken);

    // Left joins, not inner joins — an employee with no department/designation/
    // branch set must still come back (the name just stays null), not disappear
    // from results.
    private IQueryable<EmployeeDto> Project(IQueryable<Domain.Employees.Employee> source)
        => from e in source.AsNoTracking()
           join d in _db.Departments.AsNoTracking() on e.DepartmentId equals d.Id into departments
           from d in departments.DefaultIfEmpty()
           join ds in _db.Designations.AsNoTracking() on e.DesignationId equals ds.Id into designations
           from ds in designations.DefaultIfEmpty()
           join b in _db.Branches.AsNoTracking() on e.BranchId equals b.Id into branches
           from b in branches.DefaultIfEmpty()
           join sh in _db.Shifts.AsNoTracking() on e.ShiftId equals sh.Id into shifts
           from sh in shifts.DefaultIfEmpty()
           select new EmployeeDto(
               e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.DateOfJoining, e.Status.ToString(),
               e.DepartmentId, d != null ? d.Name : null,
               e.DesignationId, ds != null ? ds.Name : null,
               e.BranchId, b != null ? b.Name : null, e.ManagerId, e.UserId, e.ProbationEndDate, e.ConfirmedAt,
               e.ShiftId, sh != null ? sh.Name : null,
               sh != null ? sh.StartTime : (TimeOnly?)null, sh != null ? sh.EndTime : (TimeOnly?)null,
               e.DateOfBirth, e.Gender != null ? e.Gender.ToString() : null,
               e.MaritalStatus != null ? e.MaritalStatus.ToString() : null, e.BloodGroup,
               e.PersonalPhone, e.PersonalEmail, e.Address,
               e.EmergencyContactName, e.EmergencyContactRelationship, e.EmergencyContactPhone,
               e.NationalId, e.Pan, e.AadharNumber, e.PassportNumber, e.DrivingLicenseNumber, e.State,
               e.BankAccountNumber, e.BankIfscCode, e.BankAccountHolderName,
               e.PhotoKey != null,
               e.ResignationDate, e.NoticePeriodDays, e.LastWorkingDay);
}
