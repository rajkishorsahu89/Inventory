namespace ERP.Modules.HR.Domain.Employees.Documents;

public enum EmployeeDocumentCategory
{
    // IdProof stays as a generic fallback for any ID not covered by the specific
    // categories below (older uploads, or ID types not listed here).
    IdProof,
    Contract,
    Resume,
    Certificate,
    Other,
    Pan,
    Aadhar,
    Passport,
    DrivingLicense
}
