using System.Text.Json;

namespace ERP.Modules.HR.Application.FaceAttendance;

public class EmployeeFaceDescriptor
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    // 128-float face-api.js descriptor serialised as JSON array
    public string DescriptorJson { get; private set; } = default!;
    public DateTime EnrolledAt { get; private set; }

    private EmployeeFaceDescriptor() { }

    public static EmployeeFaceDescriptor Create(Guid tenantId, Guid employeeId, float[] descriptor)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            DescriptorJson = JsonSerializer.Serialize(descriptor),
            EnrolledAt = DateTime.UtcNow,
        };

    public float[] GetDescriptor()
        => JsonSerializer.Deserialize<float[]>(DescriptorJson)!;

    public void Update(float[] descriptor)
    {
        DescriptorJson = JsonSerializer.Serialize(descriptor);
        EnrolledAt = DateTime.UtcNow;
    }
}
