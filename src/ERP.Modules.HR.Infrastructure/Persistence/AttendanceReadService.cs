using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class AttendanceReadService : IAttendanceReadService
{
    private readonly HrDbContext _db;

    public AttendanceReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.AttendanceRecords
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.Date)
            .Select(a => new AttendanceRecordDto(a.Id, a.EmployeeId, a.Date, a.CheckInAt, a.CheckOutAt, a.Source.ToString()))
            .ToListAsync(cancellationToken);
}
