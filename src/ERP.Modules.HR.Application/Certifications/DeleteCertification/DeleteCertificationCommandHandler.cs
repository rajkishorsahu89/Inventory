using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Certifications;
using MediatR;

namespace ERP.Modules.HR.Application.Certifications.DeleteCertification;

public class DeleteCertificationCommandHandler : IRequestHandler<DeleteCertificationCommand>
{
    private readonly ICertificationRepository _certificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteCertificationCommandHandler(ICertificationRepository certificationRepository, IUnitOfWork unitOfWork)
    {
        _certificationRepository = certificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteCertificationCommand request, CancellationToken cancellationToken)
    {
        var certification = await _certificationRepository.GetById(request.CertificationId, cancellationToken);
        if (certification is null || certification.EmployeeId != request.EmployeeId)
            throw new DomainException("Certification not found.");

        await _certificationRepository.Remove(certification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
