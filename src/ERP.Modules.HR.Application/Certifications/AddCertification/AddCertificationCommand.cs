using MediatR;

namespace ERP.Modules.HR.Application.Certifications.AddCertification;

public record AddCertificationCommand(
    Guid EmployeeId, string Name, string? IssuingOrganization, DateOnly IssuedOn, DateOnly? ExpiresOn) : IRequest<Guid>;
