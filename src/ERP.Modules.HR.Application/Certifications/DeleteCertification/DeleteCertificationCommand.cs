using MediatR;

namespace ERP.Modules.HR.Application.Certifications.DeleteCertification;

public record DeleteCertificationCommand(Guid EmployeeId, Guid CertificationId) : IRequest;
