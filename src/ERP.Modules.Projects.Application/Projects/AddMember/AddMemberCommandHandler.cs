using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Projects.Domain.Projects;
using MediatR;

namespace ERP.Modules.Projects.Application.Projects.AddMember;

public class AddMemberCommandHandler : IRequestHandler<AddMemberCommand>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public AddMemberCommandHandler(
        IProjectRepository projectRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(AddMemberCommand request, CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetById(request.ProjectId, cancellationToken)
            ?? throw new DomainException("Project not found.");

        if (project.Members.Any(m => m.UserId == request.UserId))
            throw new DomainException("User is already a member of this project.");

        var member = ProjectMember.Create(_tenantContext.TenantId, request.ProjectId, request.UserId);
        await _projectRepository.AddMember(member, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
