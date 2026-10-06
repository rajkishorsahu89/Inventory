using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Projects.Domain.Milestones;
using ERP.Modules.Projects.Domain.Projects;
using MediatR;

namespace ERP.Modules.Projects.Application.Milestones.CreateMilestone;

public class CreateMilestoneCommandHandler : IRequestHandler<CreateMilestoneCommand, Guid>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IMilestoneRepository _milestoneRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateMilestoneCommandHandler(
        IProjectRepository projectRepository, IMilestoneRepository milestoneRepository,
        ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _milestoneRepository = milestoneRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateMilestoneCommand request, CancellationToken cancellationToken)
    {
        _ = await _projectRepository.GetById(request.ProjectId, cancellationToken)
            ?? throw new DomainException("Project not found.");

        var milestone = Milestone.Create(_tenantContext.TenantId, request.ProjectId, request.Title, request.DueDate);

        await _milestoneRepository.Add(milestone, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return milestone.Id;
    }
}
