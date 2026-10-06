using ERP.BuildingBlocks.Domain;
using ERP.Modules.Projects.Domain.Projects;
using MediatR;

namespace ERP.Modules.Projects.Application.Projects.RemoveMember;

public class RemoveMemberCommandHandler : IRequestHandler<RemoveMemberCommand>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveMemberCommandHandler(IProjectRepository projectRepository, IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RemoveMemberCommand request, CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetById(request.ProjectId, cancellationToken)
            ?? throw new DomainException("Project not found.");

        project.RemoveMember(request.UserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
