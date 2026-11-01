using ERP.Modules.HR.Application.Attendance.CheckIn;
using ERP.Modules.HR.Application.Attendance.CheckOut;
using ERP.Modules.HR.Application.FaceAttendance;
using ERP.Modules.HR.Domain.Attendance;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class FaceAttendanceService(HrDbContext db, IMediator mediator) : IFaceAttendanceService
{
    private const float MatchThreshold = 0.55f; // euclidean distance; lower = stricter

    public async Task<IReadOnlyList<EnrolledFaceDto>> GetEnrolledAsync(Guid tenantId, CancellationToken ct)
    {
        var descriptors = await db.FaceDescriptors
            .Where(f => f.TenantId == tenantId)
            .ToListAsync(ct);

        if (descriptors.Count == 0) return [];

        var employeeIds = descriptors.Select(d => d.EmployeeId).ToHashSet();
        var employees = await db.Employees
            .Where(e => e.TenantId == tenantId && employeeIds.Contains(e.Id))
            .Select(e => new { e.Id, Name = e.FirstName + " " + e.LastName, e.EmployeeCode, e.PhotoKey })
            .ToListAsync(ct);

        var empMap = employees.ToDictionary(e => e.Id);

        return descriptors
            .Select(d =>
            {
                var emp = empMap.GetValueOrDefault(d.EmployeeId);
                return new EnrolledFaceDto(d.EmployeeId, emp?.Name ?? d.EmployeeId.ToString(), emp?.EmployeeCode, emp?.PhotoKey, d.EnrolledAt);
            })
            .ToList();
    }

    public async Task EnrollAsync(Guid tenantId, Guid employeeId, float[] descriptor, CancellationToken ct)
    {
        // Check ignoring query filter so we always find the row regardless of tenant-context state
        var existing = await db.FaceDescriptors
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.EmployeeId == employeeId, ct);

        if (existing is not null)
        {
            existing.Update(descriptor);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            try
            {
                db.FaceDescriptors.Add(EmployeeFaceDescriptor.Create(tenantId, employeeId, descriptor));
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Concurrent insert hit the unique index — detach the failed entry and update instead
                db.ChangeTracker.Clear();
                var row = await db.FaceDescriptors
                    .IgnoreQueryFilters()
                    .FirstAsync(f => f.TenantId == tenantId && f.EmployeeId == employeeId, ct);
                row.Update(descriptor);
                await db.SaveChangesAsync(ct);
            }
        }
    }

    public async Task DeleteEnrollmentAsync(Guid tenantId, Guid employeeId, CancellationToken ct)
    {
        var existing = await db.FaceDescriptors
            .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.EmployeeId == employeeId, ct);

        if (existing is not null)
        {
            db.FaceDescriptors.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<FaceMatchResult> VerifyAndClockAsync(Guid tenantId, float[] probe, string source, double? latitude, double? longitude, bool preview, CancellationToken ct)
    {
        var enrolled = await db.FaceDescriptors
            .Where(f => f.TenantId == tenantId)
            .ToListAsync(ct);

        if (enrolled.Count == 0)
            return new FaceMatchResult(false, null, null, null, null);

        // Find nearest neighbour by Euclidean distance
        (EmployeeFaceDescriptor best, float bestDist) = (enrolled[0], float.MaxValue);
        foreach (var fd in enrolled)
        {
            var dist = EuclideanDistance(probe, fd.GetDescriptor());
            if (dist < bestDist)
            {
                bestDist = dist;
                best = fd;
            }
        }

        if (bestDist > MatchThreshold)
            return new FaceMatchResult(false, null, null, null, bestDist);

        // Determine employee name
        var emp = await db.Employees
            .Where(e => e.Id == best.EmployeeId)
            .Select(e => new { Name = e.FirstName + " " + e.LastName })
            .FirstOrDefaultAsync(ct);

        // Determine check-in vs check-out based on today's attendance record state
        var attendanceSource = source == "biometric" ? AttendanceSource.Biometric : AttendanceSource.Face;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var existing = await db.AttendanceRecords
            .Include(r => r.Sessions)
            .Where(r => r.EmployeeId == best.EmployeeId && r.Date == today)
            .FirstOrDefaultAsync(ct);

        // Open session (checked in, not yet checked out) → check out
        if (existing is not null && existing.CheckOutAt is null)
        {
            if (!preview)
                await mediator.Send(new CheckOutCommand(existing.Id), ct);
            return new FaceMatchResult(true, best.EmployeeId, emp?.Name, preview ? "WouldCheckOut" : "CheckedOut", bestDist, existing.CheckInAt);
        }

        // No record today, or record is fully checked out → check in (or resume after break)
        if (!preview)
            await mediator.Send(new CheckInCommand(best.EmployeeId, attendanceSource, latitude, longitude), ct);
        return new FaceMatchResult(true, best.EmployeeId, emp?.Name, preview ? "WouldCheckIn" : "CheckedIn", bestDist, null);
    }

    private static float EuclideanDistance(float[] a, float[] b)
    {
        if (a.Length != b.Length) return float.MaxValue;
        float sum = 0;
        for (int i = 0; i < a.Length; i++)
        {
            var diff = a[i] - b[i];
            sum += diff * diff;
        }
        return MathF.Sqrt(sum);
    }
}
