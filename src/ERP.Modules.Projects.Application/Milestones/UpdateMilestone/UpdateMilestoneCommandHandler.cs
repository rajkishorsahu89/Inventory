using ERP.BuildingBlocks.Domain;
using ERP.Modules.Projects.Domain.Milestones;
using MediatR;

namespace ERP.Modules.Projects.Application.Milestones.UpdateMilestone;

public class UpdateMilestoneCommandHandler : IRequestHandler<UpdateMilestoneCommand>
{
    private readonly IMilestoneRepository _milestoneRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMilestoneCommandHandler(IMilestoneRepository milestoneRepository, IUnitOfWork unitOfWork)
    {
        _milestoneRepository = milestoneRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateMilestoneCommand request, CancellationToken cancellationToken)
    {
        var milestone = await _milestoneRepository.GetById(request.MilestoneId, cancellationToken)
            ?? throw new DomainException("Milestone not found.");

        if (milestone.ProjectId != request.ProjectId)
            throw new DomainException("Milestone does not belong to this project.");

        milestone.Update(request.Title, request.DueDate);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
