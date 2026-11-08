using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.RejectEncashmentRequest;

public class RejectEncashmentRequestCommandHandler : IRequestHandler<RejectEncashmentRequestCommand>
{
    private readonly ILeaveEncashmentRequestRepository _repo;
    private readonly IUnitOfWork _unitOfWork;

    public RejectEncashmentRequestCommandHandler(
        ILeaveEncashmentRequestRepository repo,
        IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectEncashmentRequestCommand request, CancellationToken cancellationToken)
    {
        var encashment = await _repo.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Encashment request not found.");
        encashment.Reject();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
