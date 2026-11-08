using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.ProcessEncashmentRequest;

public class ProcessEncashmentRequestCommandHandler : IRequestHandler<ProcessEncashmentRequestCommand>
{
    private readonly ILeaveEncashmentRequestRepository _repo;
    private readonly IUnitOfWork _unitOfWork;

    public ProcessEncashmentRequestCommandHandler(
        ILeaveEncashmentRequestRepository repo,
        IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ProcessEncashmentRequestCommand request, CancellationToken cancellationToken)
    {
        var encashment = await _repo.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Encashment request not found.");
        encashment.Process();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
