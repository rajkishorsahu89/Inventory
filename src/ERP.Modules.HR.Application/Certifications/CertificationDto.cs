namespace ERP.Modules.HR.Application.Certifications;

public record CertificationDto(
    Guid Id, Guid EmployeeId, string Name, string? IssuingOrganization, DateOnly IssuedOn, DateOnly? ExpiresOn);

public record ExpiringCertificationDto(
    Guid Id, Guid EmployeeId, string EmployeeName, string Name, string? IssuingOrganization, DateOnly ExpiresOn);
