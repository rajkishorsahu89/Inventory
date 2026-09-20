using MediatR;

namespace ERP.Modules.HR.Application.Certifications.GetExpiringCertifications;

public record GetExpiringCertificationsQuery(int WithinDays) : IRequest<IReadOnlyList<ExpiringCertificationDto>>;
