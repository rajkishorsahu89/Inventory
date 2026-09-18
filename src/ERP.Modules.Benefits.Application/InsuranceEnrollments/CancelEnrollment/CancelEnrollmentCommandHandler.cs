using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.InsuranceEnrollments;
using MediatR;

namespace ERP.Modules.Benefits.Application.InsuranceEnrollments.CancelEnrollment;

public class CancelEnrollmentCommandHandler : IRequestHandler<CancelEnrollmentCommand>
{
    private readonly IInsuranceEnrollmentRepository _enrollmentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CancelEnrollmentCommandHandler(IInsuranceEnrollmentRepository enrollmentRepository, IUnitOfWork unitOfWork)
    {
        _enrollmentRepository = enrollmentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CancelEnrollmentCommand request, CancellationToken cancellationToken)
    {
        var enrollment = await _enrollmentRepository.GetById(request.EnrollmentId, cancellationToken)
            ?? throw new DomainException("Enrollment not found.");

        enrollment.Cancel();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
