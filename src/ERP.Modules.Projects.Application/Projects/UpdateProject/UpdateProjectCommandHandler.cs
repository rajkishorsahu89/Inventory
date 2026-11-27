using ERP.BuildingBlocks.Domain;
using ERP.Modules.Projects.Domain.Projects;
using MediatR;

namespace ERP.Modules.Projects.Application.Projects.UpdateProject;

public class UpdateProjectCommandHandler : IRequestHandler<UpdateProjectCommand>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProjectCommandHandler(IProjectRepository projectRepository, IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateProjectCommand request, CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Project not found.");

        project.Update(request.Name, request.Description, request.Status,
            request.StartDate, request.EndDate, request.Budget, request.OwnerId,
            request.ContractId, request.SalesOrderId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
