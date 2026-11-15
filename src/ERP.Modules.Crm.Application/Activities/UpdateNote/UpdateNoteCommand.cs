using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Activities;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.UpdateNote;

public record UpdateNoteCommand(Guid ActivityId, string Notes, Guid RequestingUserId) : IRequest;

public class UpdateNoteCommandHandler : IRequestHandler<UpdateNoteCommand>
{
    private readonly IActivityRepository _activities;
    private readonly IUnitOfWork _uow;

    public UpdateNoteCommandHandler(IActivityRepository activities, IUnitOfWork uow)
    {
        _activities = activities;
        _uow = uow;
    }

    public async Task Handle(UpdateNoteCommand request, CancellationToken cancellationToken)
    {
        var activity = await _activities.GetById(request.ActivityId, cancellationToken)
            ?? throw new DomainException("Activity not found.");
        activity.UpdateNote(request.Notes, request.RequestingUserId);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
