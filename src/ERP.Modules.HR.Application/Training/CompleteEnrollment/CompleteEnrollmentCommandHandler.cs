using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Training;
using MediatR;

namespace ERP.Modules.HR.Application.Training.CompleteEnrollment;

public class CompleteEnrollmentCommandHandler : IRequestHandler<CompleteEnrollmentCommand>
{
    private readonly ITrainingRepository _trainingRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CompleteEnrollmentCommandHandler(ITrainingRepository trainingRepository, IUnitOfWork unitOfWork)
    {
        _trainingRepository = trainingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CompleteEnrollmentCommand request, CancellationToken cancellationToken)
    {
        var enrollment = await _trainingRepository.GetEnrollmentById(request.EnrollmentId, cancellationToken)
            ?? throw new DomainException("Enrollment not found.");
        enrollment.Complete(request.Score, request.Notes);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
