using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Training;
using MediatR;

namespace ERP.Modules.HR.Application.Training.EnrollEmployee;

public class EnrollEmployeeCommandHandler : IRequestHandler<EnrollEmployeeCommand, Guid>
{
    private readonly ITrainingRepository _trainingRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public EnrollEmployeeCommandHandler(ITrainingRepository trainingRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _trainingRepository = trainingRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(EnrollEmployeeCommand request, CancellationToken cancellationToken)
    {
        var training = await _trainingRepository.GetById(request.TrainingId, cancellationToken)
            ?? throw new DomainException("Training not found.");

        if (training.Status != TrainingStatus.Published)
            throw new DomainException("Employees can only be enrolled in published trainings.");

        var existing = await _trainingRepository.GetEnrollment(request.TrainingId, request.EmployeeId, cancellationToken);
        if (existing is { Status: EnrollmentStatus.Enrolled })
            throw new DomainException("Employee is already enrolled in this training.");

        var enrollment = TrainingEnrollment.Create(_tenantContext.TenantId, request.TrainingId, request.EmployeeId);
        await _trainingRepository.AddEnrollment(enrollment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return enrollment.Id;
    }
}
