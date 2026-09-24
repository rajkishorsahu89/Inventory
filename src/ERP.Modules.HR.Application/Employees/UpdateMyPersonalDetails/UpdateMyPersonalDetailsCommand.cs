using MediatR;

namespace ERP.Modules.HR.Application.Employees.UpdateMyPersonalDetails;

// Deliberately narrower than admin's UpdateEmployeePersonalDetailsCommand — no
// DateOfBirth/Gender/MaritalStatus/BloodGroup/NationalId/Pan/State/bank fields.
// Those stay HR-verified; an employee can only self-edit how to reach them.
public record UpdateMyPersonalDetailsCommand(
    string? PersonalPhone,
    string? PersonalEmail,
    string? Address,
    string? EmergencyContactName,
    string? EmergencyContactRelationship,
    string? EmergencyContactPhone) : IRequest;
