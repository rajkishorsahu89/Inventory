using MediatR;

namespace ERP.Modules.HR.Application.Employees.UpdatePersonalDetails;

public record UpdateEmployeePersonalDetailsCommand(
    Guid EmployeeId,
    DateOnly? DateOfBirth,
    string? Gender,
    string? MaritalStatus,
    string? BloodGroup,
    string? PersonalPhone,
    string? PersonalEmail,
    string? Address,
    string? EmergencyContactName,
    string? EmergencyContactRelationship,
    string? EmergencyContactPhone,
    string? NationalId,
    string? Pan,
    string? AadharNumber,
    string? PassportNumber,
    string? DrivingLicenseNumber,
    string? State,
    string? BankAccountNumber,
    string? BankIfscCode,
    string? BankAccountHolderName) : IRequest;
