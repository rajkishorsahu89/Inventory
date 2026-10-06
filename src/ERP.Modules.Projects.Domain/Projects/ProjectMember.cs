namespace ERP.Modules.Projects.Domain.Projects;

public class ProjectMember
{
    public Guid Id { get; private set; }
    public Guid ProjectId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }

    private ProjectMember() { }

    public static ProjectMember Create(Guid tenantId, Guid projectId, Guid userId)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, ProjectId = projectId, UserId = userId };
}
