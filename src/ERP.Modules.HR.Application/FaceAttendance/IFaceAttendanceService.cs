namespace ERP.Modules.HR.Application.FaceAttendance;

public interface IFaceAttendanceService
{
    Task<IReadOnlyList<EnrolledFaceDto>> GetEnrolledAsync(Guid tenantId, CancellationToken ct);
    Task EnrollAsync(Guid tenantId, Guid employeeId, float[] descriptor, CancellationToken ct);
    Task DeleteEnrollmentAsync(Guid tenantId, Guid employeeId, CancellationToken ct);
    Task<FaceMatchResult> VerifyAndClockAsync(Guid tenantId, float[] descriptor, string source, CancellationToken ct);
}

public record EnrolledFaceDto(Guid EmployeeId, string EmployeeName, string? EmployeeCode, string? PhotoKey, DateTime EnrolledAt);

// Distance threshold: face-api.js SSD descriptors → 0.6 is a common cutoff
public record FaceMatchResult(bool Matched, Guid? EmployeeId, string? EmployeeName, string? AttendanceAction, float? Distance);

public record FaceEnrollRequest(Guid EmployeeId, float[] Descriptor);
public record FaceVerifyRequest(float[] Descriptor, string Source = "face-kiosk");
