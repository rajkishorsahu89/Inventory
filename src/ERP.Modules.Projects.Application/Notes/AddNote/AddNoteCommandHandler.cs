using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Projects.Domain.Notes;
using ERP.Modules.Projects.Domain.Projects;
using MediatR;

namespace ERP.Modules.Projects.Application.Notes.AddNote;

public class AddNoteCommandHandler : IRequestHandler<AddNoteCommand, Guid>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectNoteRepository _noteRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public AddNoteCommandHandler(
        IProjectRepository projectRepository, IProjectNoteRepository noteRepository,
        ITenantContext tenantContext, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _noteRepository = noteRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddNoteCommand request, CancellationToken cancellationToken)
    {
        _ = await _projectRepository.GetById(request.ProjectId, cancellationToken)
            ?? throw new DomainException("Project not found.");

        var note = ProjectNote.Create(_tenantContext.TenantId, request.ProjectId, request.Text, _currentUserContext.DisplayName);

        await _noteRepository.Add(note, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return note.Id;
    }
}
