using ERP.BuildingBlocks.Domain;
using IfscValidator = ERP.BuildingBlocks.Compliance.Ifsc;
using PanValidator = ERP.BuildingBlocks.Compliance.Pan;

namespace ERP.Modules.HR.Domain.Employees;

public class Employee : Entity
{
    // A short, human-readable identifier ("EMP-0001") for payslips, ID cards, and
    // conversations with HR, where the internal Guid Id is unusable — assigned once
    // at creation (see CreateEmployeeCommandHandler) and never changed afterward.
    public string EmployeeCode { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public DateOnly DateOfJoining { get; private set; }
    public EmployeeStatus Status { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? DesignationId { get; private set; }
    public Guid? BranchId { get; private set; }

    // DepartmentId, DesignationId, BranchId and ManagerId are all plain references (another
    // aggregate's Id, same tenant), not navigation properties — consistent with how
    // other aggregates in this module point at each other (e.g.
    // LeaveRequest.EmployeeId). None are required: not every org needs
    // department/title/reporting-line structure modelled on day one.
    public Guid? ManagerId { get; private set; }

    // Which defined work schedule (Shifts/Shift.cs) this employee is expected to
    // follow — used by AttendanceReadService to flag a late check-in. Deliberately
    // not threaded through Create/Update like the other org fields above: assigning
    // a shift is a separate concern from editing an employee's core record, set via
    // its own AssignShift mutator (same "one small focused mutator" shape as
    // LinkUser below), so this doesn't cascade into EmployeeJobHistory or
    // HireApplicationCommandHandler.
    public Guid? ShiftId { get; private set; }

    // Links this record to the platform User who can log in as this employee for
    // Employee Self Service (§9 Phase 1 / ESS). Null until an admin links an
    // account — an Employee can exist in HR before the person ever logs in.
    public Guid? UserId { get; private set; }

    // Personal details (below) are all optional and edited separately from the
    // identity/org fields above via UpdatePersonalDetails — nobody is required to
    // fill these in on day one, and they don't participate in any domain invariant
    // the way DateOfJoining/Status/ManagerId do.
    public DateOnly? DateOfBirth { get; private set; }
    public Gender? Gender { get; private set; }
    public MaritalStatus? MaritalStatus { get; private set; }
    public string? BloodGroup { get; private set; }
    public string? PersonalPhone { get; private set; }
    public string? PersonalEmail { get; private set; }
    public string? Address { get; private set; }
    public string? EmergencyContactName { get; private set; }
    public string? EmergencyContactRelationship { get; private set; }
    public string? EmergencyContactPhone { get; private set; }
    public string? NationalId { get; private set; }

    // Indian Income Tax PAN — validated on write (Pan.IsValid), stored normalized
    // (uppercase, trimmed). Named for what it actually is (statutory forms like
    // Form 16/24Q need it unambiguously), not the vaguer "TaxId" this field used to
    // be called before compliance exports needed to rely on it.
    public string? Pan { get; private set; }

    // Plain free-text numbers, same treatment as Pan/NationalId above minus the
    // format validation (formats vary enough across issuers/states that a strict
    // regex would reject more real values than it catches). The scanned document
    // itself is a separate EmployeeDocument (Category = Aadhar/Passport/
    // DrivingLicense) uploaded from the employee's Documents tab — this is just
    // the number for quick reference without opening the attachment.
    public string? AadharNumber { get; private set; }
    public string? PassportNumber { get; private set; }
    public string? DrivingLicenseNumber { get; private set; }

    // The state Professional Tax is computed against — plain free text (not an
    // enum), same treatment as BloodGroup; the frontend offers a dropdown of Indian
    // state names to cut down on typos, since a typo here silently means "no PT
    // slab matches" rather than a validation error. Null until set (no PT deducted
    // until then — ProfessionalTaxCalculationService's zero-safe default).
    public string? State { get; private set; }

    // For the salary bank transfer file (SalaryBankFileBuilder) — all three null
    // until set, same "not required on day one" treatment as the rest of personal
    // details. AccountHolderName is deliberately separate from FirstName/LastName:
    // a bank account is sometimes held in a slightly different name (middle name
    // included, a maiden name, etc.) and the transfer file must match the bank's
    // records exactly, not this system's.
    public string? BankAccountNumber { get; private set; }
    public string? BankIfscCode { get; private set; }
    public string? BankAccountHolderName { get; private set; }

    // Opaque storage key for the employee's profile photo, same pattern as
    // EmployeeDocument.StorageKey — never exposed directly to clients; the
    // API serves the photo through a dedicated GET /{id}/photo endpoint.
    public string? PhotoKey { get; private set; }

    // Null ProbationEndDate means no probation period was set (e.g. senior hires
    // who skip it) — distinct from "on probation but no end date decided yet",
    // which isn't a state this models; set one via SetProbation when relevant.
    // ConfirmedAt null + ProbationEndDate set means still on probation; once
    // confirmed, ProbationEndDate is kept for history rather than cleared.
    public DateOnly? ProbationEndDate { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }

    // Notice period fields — set when an employee submits their resignation.
    // ResignationDate records when the resignation was received; NoticePeriodDays
    // is the contractual/configured length; LastWorkingDay is derived and stored
    // so dashboards can query it without recomputing on every row.
    // CancelNoticePeriod() clears all three (employee withdraws resignation).
    public DateOnly? ResignationDate { get; private set; }
    public int? NoticePeriodDays { get; private set; }
    public DateOnly? LastWorkingDay { get; private set; }

    private Employee()
    {
        // EF Core
    }

    public static Employee Create(
        Guid tenantId,
        string employeeCode,
        string firstName,
        string lastName,
        string email,
        DateOnly dateOfJoining,
        Guid? departmentId = null,
        Guid? designationId = null,
        Guid? branchId = null,
        Guid? managerId = null)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Employee email is required.");
        if (string.IsNullOrWhiteSpace(employeeCode))
            throw new DomainException("Employee code is required.");

        return new Employee
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeCode = employeeCode,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            DateOfJoining = dateOfJoining,
            Status = EmployeeStatus.Active,
            DepartmentId = departmentId,
            DesignationId = designationId,
            BranchId = branchId,
            ManagerId = managerId
        };
    }

    public void Update(string firstName, string lastName, string email, DateOnly dateOfJoining, Guid? departmentId, Guid? designationId, Guid? branchId, Guid? managerId)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Employee email is required.");
        if (managerId == Id)
            throw new DomainException("An employee cannot be their own manager.");

        FirstName = firstName;
        LastName = lastName;
        Email = email;
        DateOfJoining = dateOfJoining;
        DepartmentId = departmentId;
        DesignationId = designationId;
        BranchId = branchId;
        ManagerId = managerId;
    }

    public void UpdatePersonalDetails(
        DateOnly? dateOfBirth,
        Gender? gender,
        MaritalStatus? maritalStatus,
        string? bloodGroup,
        string? personalPhone,
        string? personalEmail,
        string? address,
        string? emergencyContactName,
        string? emergencyContactRelationship,
        string? emergencyContactPhone,
        string? nationalId,
        string? pan,
        string? state,
        string? bankAccountNumber,
        string? bankIfscCode,
        string? bankAccountHolderName,
        string? aadharNumber = null,
        string? passportNumber = null,
        string? drivingLicenseNumber = null)
    {
        if (!PanValidator.IsValid(pan))
            throw new DomainException("PAN must be in the format AAAAA9999A.");
        if (!IfscValidator.IsValid(bankIfscCode))
            throw new DomainException("IFSC code must be in the format AAAA0999999.");

        DateOfBirth = dateOfBirth;
        Gender = gender;
        MaritalStatus = maritalStatus;
        BloodGroup = bloodGroup;
        PersonalPhone = personalPhone;
        PersonalEmail = personalEmail;
        Address = address;
        EmergencyContactName = emergencyContactName;
        EmergencyContactRelationship = emergencyContactRelationship;
        EmergencyContactPhone = emergencyContactPhone;
        NationalId = nationalId;
        this.Pan = string.IsNullOrWhiteSpace(pan) ? null : PanValidator.Normalize(pan);
        State = state;
        BankAccountNumber = bankAccountNumber;
        BankIfscCode = string.IsNullOrWhiteSpace(bankIfscCode) ? null : IfscValidator.Normalize(bankIfscCode);
        BankAccountHolderName = bankAccountHolderName;
        AadharNumber = aadharNumber;
        PassportNumber = passportNumber;
        DrivingLicenseNumber = drivingLicenseNumber;
    }

    public void Offboard()
    {
        if (Status == EmployeeStatus.Offboarded)
            throw new DomainException("Employee is already offboarded.");

        Status = EmployeeStatus.Offboarded;
        Raise(new EmployeeOffboardedEvent(TenantId, Id, UserId));
    }

    public void AssignShift(Guid? shiftId)
    {
        ShiftId = shiftId;
    }

    public void LinkUser(Guid userId)
    {
        if (UserId is not null && UserId != userId)
            throw new DomainException("This employee is already linked to a different user account.");

        UserId = userId;
    }

    // Called once, right after Create, when whoever's creating the employee also
    // picked a role for them — not part of Create itself since most creation paths
    // (bulk CSV import) don't grant a login at all. Doesn't set UserId itself: the
    // resulting login is created asynchronously by ERP.Platform.Users, and this
    // employee's record only gets linked to it later via the existing LinkUser
    // action, the same manual step used for any pre-existing account.
    public void RequestInvite(string roleName)
    {
        Raise(new EmployeeInvitedEvent(TenantId, Id, Email, FirstName, LastName, roleName));
    }

    public void SetPhoto(string? photoKey)
    {
        PhotoKey = photoKey;
    }

    public void StartNoticePeriod(DateOnly resignationDate, int noticePeriodDays)
    {
        if (Status == EmployeeStatus.Offboarded || Status == EmployeeStatus.Terminated)
            throw new DomainException("Employee has already left the organisation.");
        if (noticePeriodDays < 0)
            throw new DomainException("Notice period days cannot be negative.");

        ResignationDate = resignationDate;
        NoticePeriodDays = noticePeriodDays;
        LastWorkingDay = resignationDate.AddDays(noticePeriodDays);
        Status = EmployeeStatus.OnNoticePeriod;
    }

    public void CancelNoticePeriod()
    {
        if (ResignationDate is null)
            throw new DomainException("No active notice period to cancel.");

        ResignationDate = null;
        NoticePeriodDays = null;
        LastWorkingDay = null;
        Status = EmployeeStatus.Active;
    }

    public void MarkTerminated()
    {
        if (Status != EmployeeStatus.OnNoticePeriod)
            throw new DomainException("Only an employee on notice can be marked terminated.");

        Status = EmployeeStatus.Terminated;
    }

    public void SetProbation(DateOnly? probationEndDate)
    {
        if (ConfirmedAt is not null)
            throw new DomainException("This employee has already been confirmed and is no longer on probation.");

        ProbationEndDate = probationEndDate;
    }

    public void Confirm()
    {
        if (ConfirmedAt is not null)
            throw new DomainException("This employee has already been confirmed.");

        ConfirmedAt = DateTimeOffset.UtcNow;
    }
}
