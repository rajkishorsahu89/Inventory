namespace ERP.Modules.HR.Application.Activity;

public class ActivityHeartbeat
{
    public Guid Id { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid TenantId { get; private set; }
    public DateTime Timestamp { get; private set; }
    public bool IsActive { get; private set; }
    public string? PageRoute { get; private set; }
    public string? AppName { get; private set; }
    public string? WindowTitle { get; private set; }

    private ActivityHeartbeat() { }

    public static ActivityHeartbeat Create(Guid employeeId, Guid tenantId, bool isActive, string? pageRoute, string? appName = null, string? windowTitle = null)
        => new()
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            TenantId = tenantId,
            Timestamp = DateTime.UtcNow,
            IsActive = isActive,
            PageRoute = pageRoute,
            AppName = appName,
            WindowTitle = windowTitle,
        };
}

public class EmployeeActivitySummary
{
    public Guid Id { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid TenantId { get; private set; }
    public DateTime Date { get; private set; }
    public int ActiveSeconds { get; private set; }
    public int IdleSeconds { get; private set; }
    public DateTime? LastSeenAt { get; private set; }

    private EmployeeActivitySummary() { }

    public static EmployeeActivitySummary Create(Guid employeeId, Guid tenantId, DateTime date)
        => new()
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            TenantId = tenantId,
            Date = date.Date,
            ActiveSeconds = 0,
            IdleSeconds = 0,
        };

    public void AddHeartbeat(bool isActive, int intervalSeconds = 60)
    {
        if (isActive) ActiveSeconds += intervalSeconds;
        else IdleSeconds += intervalSeconds;
        LastSeenAt = DateTime.UtcNow;
    }

    // Merges ActivityWatch seconds — keeps whichever source reported more active time
    public void MergeAwSeconds(int activeSeconds, int idleSeconds)
    {
        if (activeSeconds > ActiveSeconds) ActiveSeconds = activeSeconds;
        if (idleSeconds > IdleSeconds) IdleSeconds = idleSeconds;
    }
}
