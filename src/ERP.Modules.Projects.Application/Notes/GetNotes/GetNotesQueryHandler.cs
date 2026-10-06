using MediatR;

namespace ERP.Modules.Projects.Application.Notes.GetNotes;

public class GetNotesQueryHandler : IRequestHandler<GetNotesQuery, IReadOnlyList<ProjectNoteDto>>
{
    private readonly IProjectNoteReadService _readService;

    public GetNotesQueryHandler(IProjectNoteReadService readService) => _readService = readService;

    public Task<IReadOnlyList<ProjectNoteDto>> Handle(GetNotesQuery request, CancellationToken cancellationToken)
        => _readService.GetByProject(request.ProjectId, cancellationToken);
}
