using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Projects.Domain.Projects;
using MediatR;

namespace ERP.Modules.Projects.Application.Projects.CreateProject;

public class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, Guid>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProjectCommandHandler(
        IProjectRepository projectRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        var project = Project.Create(
            _tenantContext.TenantId, request.Name, request.Description, request.Status,
            request.StartDate, request.EndDate, request.Budget, request.OwnerId,
            request.ContractId, request.SalesOrderId);

        await _projectRepository.Add(project, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return project.Id;
    }
}
