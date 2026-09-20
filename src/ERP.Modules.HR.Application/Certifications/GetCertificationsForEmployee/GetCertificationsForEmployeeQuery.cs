using MediatR;

namespace ERP.Modules.HR.Application.Certifications.GetCertificationsForEmployee;

public record GetCertificationsForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<CertificationDto>>;
