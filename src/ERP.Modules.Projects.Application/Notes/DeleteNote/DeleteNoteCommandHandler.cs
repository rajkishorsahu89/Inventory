using ERP.BuildingBlocks.Domain;
using ERP.Modules.Projects.Domain.Notes;
using MediatR;

namespace ERP.Modules.Projects.Application.Notes.DeleteNote;

public class DeleteNoteCommandHandler : IRequestHandler<DeleteNoteCommand>
{
    private readonly IProjectNoteRepository _noteRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteNoteCommandHandler(IProjectNoteRepository noteRepository, IUnitOfWork unitOfWork)
    {
        _noteRepository = noteRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await _noteRepository.GetById(request.NoteId, cancellationToken)
            ?? throw new DomainException("Note not found.");

        if (note.ProjectId != request.ProjectId)
            throw new DomainException("Note does not belong to this project.");

        _noteRepository.Remove(note);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
