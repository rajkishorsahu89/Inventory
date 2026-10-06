using ERP.BuildingBlocks.Domain;
using ERP.Modules.Projects.Domain.Milestones;
using MediatR;

namespace ERP.Modules.Projects.Application.Milestones.DeleteMilestone;

public class DeleteMilestoneCommandHandler : IRequestHandler<DeleteMilestoneCommand>
{
    private readonly IMilestoneRepository _milestoneRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMilestoneCommandHandler(IMilestoneRepository milestoneRepository, IUnitOfWork unitOfWork)
    {
        _milestoneRepository = milestoneRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteMilestoneCommand request, CancellationToken cancellationToken)
    {
        var milestone = await _milestoneRepository.GetById(request.MilestoneId, cancellationToken)
            ?? throw new DomainException("Milestone not found.");

        if (milestone.ProjectId != request.ProjectId)
            throw new DomainException("Milestone does not belong to this project.");

        _milestoneRepository.Remove(milestone);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
