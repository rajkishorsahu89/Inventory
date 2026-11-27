using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Subscriptions;

public record PlanDefinition(string[] ModuleCodes, string[] PermissionCodes);

// Placeholder for the real Plan/Feature catalog table §3.2 already flags as a gap
// ("Modules/Permissions are hardcoded string codes today, not a real catalog").
// Consolidates what used to be duplicated ad-hoc in DevTenantSeeder's permission
// list — one definition of "what HRMS Enterprise grants," not two.
public static class PlanCatalog
{
    public static readonly IReadOnlyDictionary<string, PlanDefinition> Plans = new Dictionary<string, PlanDefinition>
    {
        ["STARTER"] = new PlanDefinition(
            ModuleCodes: ["HR", "FINANCE", "CRM", "INVENTORY", "PURCHASE", "SALES"],
            PermissionCodes:
            [
                "Employee.Create", "Employee.View", "Employee.Update", "Employee.Onboard", "Employee.Offboard", "Employee.LinkUser",
                "Attendance.CheckIn", "Attendance.View", "Attendance.Manage",
                "Leave.Request", "Leave.Approve", "Leave.View", "Leave.ManagePolicy",
                "Holiday.View", "Holiday.Manage",
                "ESS.View", "ESS.CheckIn", "ESS.RequestLeave", "ESS.SignDocument", "ESS.UpdateOwnProfile", "ESS.RaiseCase",
                "Team.View", "Leave.ApproveTeam",
                "Lead.Create", "Lead.View", "Lead.Manage",
                "Contact.Create", "Contact.View",
                "Opportunity.Create", "Opportunity.View", "Opportunity.Manage",
                "Automation.View", "Automation.Manage",
                "AiCallAgent.View", "AiCallAgent.Manage",
                "User.Manage",
                "Organisation.ManageAnnouncements",
                "Organisation.ManageDocuments",
                "Organisation.ManageEmail",
                "Billing.View", "Billing.Manage",
            ]),

        ["PROFESSIONAL"] = new PlanDefinition(
            ModuleCodes: ["HR", "PAYROLL", "FINANCE", "CRM", "INVENTORY", "PURCHASE", "SALES", "PRODUCTION", "POS", "QUALITY"],
            PermissionCodes:
            [
                "Employee.Create", "Employee.View", "Employee.Update", "Employee.Onboard", "Employee.Offboard", "Employee.LinkUser",
                "Attendance.CheckIn", "Attendance.View", "Attendance.Manage",
                "Leave.Request", "Leave.Approve", "Leave.View", "Leave.ManagePolicy",
                "Holiday.View", "Holiday.Manage",
                "ESS.View", "ESS.CheckIn", "ESS.RequestLeave", "ESS.SignDocument", "ESS.UpdateOwnProfile",
                "ESS.SubmitClaim", "ESS.RequestLoan", "ESS.SubmitTaxDeclaration", "ESS.RaiseCase",
                "Team.View", "Leave.ApproveTeam",
                "Goal.ManageOwn", "Goal.ViewTeam", "Review.ManageTeam", "Review.ManageCycle", "Review.Acknowledge",
                "Recruitment.View", "Recruitment.Manage",
                "Asset.View", "Asset.Manage",
                "EmployeeCase.View", "EmployeeCase.Manage",
                "Survey.View", "Survey.Manage", "ESS.RespondToSurvey",
                "SalaryStructure.Set", "SalaryStructure.View", "SalaryRevision.RequestTeam",
                "Payroll.Run", "Payroll.View", "Payroll.Approve",
                "SalaryBankFile.Export",
                "Loan.Approve", "Loan.View",
                "Reimbursement.Approve", "Reimbursement.View",
                "Bonus.Manage", "Bonus.View",
                "Tax.Manage", "Tax.View",
                "TaxDeclaration.Manage", "TaxDeclaration.View",
                "Lead.Create", "Lead.View", "Lead.Manage",
                "Contact.Create", "Contact.View",
                "Opportunity.Create", "Opportunity.View", "Opportunity.Manage",
                "Automation.View", "Automation.Manage",
                "AiCallAgent.View", "AiCallAgent.Manage",
                "Project.View", "Project.Manage",
                "User.Manage",
                "Organisation.ManageComplianceProfile",
                "Organisation.ManageAnnouncements",
                "Organisation.ManageDocuments",
                "Organisation.ManageEmail",
                "Billing.View", "Billing.Manage",
            ]),

        ["ENTERPRISE"] = new PlanDefinition(
            ModuleCodes: ["HR", "PAYROLL", "BENEFITS", "FINANCE", "CRM", "INVENTORY", "PURCHASE", "SALES",
                          "PRODUCTION", "POS", "QUALITY", "ASSETS", "PROJECTS", "CAREERS",
                          "CUSTOMER_PORTAL", "SUPPLIER_PORTAL"],
            PermissionCodes:
            [
                "Employee.Create", "Employee.View", "Employee.LinkUser", "Employee.Update", "Employee.Onboard", "Employee.Offboard",
                "Attendance.CheckIn", "Attendance.View", "Attendance.Manage",
                "Leave.Request", "Leave.Approve", "Leave.View", "Leave.ManagePolicy",
                "Holiday.View", "Holiday.Manage",
                "ESS.View", "ESS.CheckIn", "ESS.RequestLeave", "ESS.SignDocument", "ESS.UpdateOwnProfile",
                "Team.View", "Leave.ApproveTeam",
                "Goal.ManageOwn", "Goal.ViewTeam", "Review.ManageTeam", "Review.ManageCycle", "Review.Acknowledge",
                "Recruitment.View", "Recruitment.Manage",
                "Asset.View", "Asset.Manage",
                "EmployeeCase.View", "EmployeeCase.Manage", "ESS.RaiseCase",
                "Survey.View", "Survey.Manage", "ESS.RespondToSurvey",
                "BiometricDevice.View", "BiometricDevice.Manage",
                "SalaryStructure.Set", "SalaryStructure.View", "SalaryRevision.RequestTeam",
                "Payroll.Run", "Payroll.View", "Payroll.Approve",
                "SalaryBankFile.Export",
                "Loan.Approve", "Loan.View", "ESS.RequestLoan",
                "Reimbursement.Approve", "Reimbursement.View", "ESS.SubmitClaim",
                "Bonus.Manage", "Bonus.View",
                "Pf.Enrol", "Pf.Manage", "Pf.View",
                "PfEcr.Export",
                "Esi.Enrol", "Esi.Manage", "Esi.View",
                "EsiReturn.Export",
                "Insurance.Manage", "Insurance.View", "ESS.EnrolInsurance",
                "Tax.Manage", "Tax.View",
                "TaxCompliance.Export",
                "TaxDeclaration.Manage", "TaxDeclaration.View", "ESS.SubmitTaxDeclaration",
                "PriorEmployerIncome.Manage", "PriorEmployerIncome.View", "ESS.SubmitPriorEmployerIncome",
                "User.Manage",
                "Organisation.ManageComplianceProfile",
                "Organisation.ManageAnnouncements",
                "Organisation.ManageDocuments",
                "Organisation.ManageEmail",
                "Lead.Create", "Lead.View", "Lead.Manage",
                "Contact.Create", "Contact.View",
                "Opportunity.Create", "Opportunity.View", "Opportunity.Manage",
                "Automation.View", "Automation.Manage",
                "AiCallAgent.View", "AiCallAgent.Manage",
                "Project.View", "Project.Manage",
                "Inventory.View", "Inventory.Manage",
                "Purchasing.View", "Purchasing.Manage",
                "Sales.View", "Sales.Manage", "Sales.Approve",
                "Quality.View", "Quality.Manage",
                "Finance.View", "Finance.Manage",
                "Production.View", "Production.Manage",
                "Pos.View", "Pos.Manage",
                "FixedAsset.View", "FixedAsset.Manage", "FixedAsset.ApproveTransfer",
                "Contract.View", "Contract.Manage",
                "Maintenance.View", "Maintenance.Manage",
                "Subscription.View", "Subscription.Manage",
                "Workflow.View", "Workflow.Manage",
                "Billing.View", "Billing.Manage",
            ]),

        ["HRMS_ENTERPRISE"] = new PlanDefinition(
            // §3.5: "HRMS Enterprise: + Payroll, Tax, PF/EPF, ESI, NPS..." — this is
            // where that tier definition actually gets enforced.
            ModuleCodes: ["HR", "PAYROLL", "BENEFITS", "TAX", "CRM", "PROJECTS"],
            PermissionCodes:
            [
                "Employee.Create", "Employee.View", "Employee.LinkUser", "Employee.Update", "Employee.Onboard", "Employee.Offboard",
                "Attendance.CheckIn", "Attendance.View", "Attendance.Manage",
                "Leave.Request", "Leave.Approve", "Leave.View", "Leave.ManagePolicy",
                "Holiday.View", "Holiday.Manage",
                "ESS.View", "ESS.CheckIn", "ESS.RequestLeave", "ESS.SignDocument", "ESS.UpdateOwnProfile",
                "Team.View", "Leave.ApproveTeam",
                "Goal.ManageOwn", "Goal.ViewTeam", "Review.ManageTeam", "Review.ManageCycle", "Review.Acknowledge",
                "Recruitment.View", "Recruitment.Manage",
                "Asset.View", "Asset.Manage",
                "EmployeeCase.View", "EmployeeCase.Manage", "ESS.RaiseCase",
                "Survey.View", "Survey.Manage", "ESS.RespondToSurvey",
                "BiometricDevice.View", "BiometricDevice.Manage",
                "SalaryStructure.Set", "SalaryStructure.View", "SalaryRevision.RequestTeam",
                "Payroll.Run", "Payroll.View", "Payroll.Approve",
                "SalaryBankFile.Export",
                "Loan.Approve", "Loan.View", "ESS.RequestLoan",
                "Reimbursement.Approve", "Reimbursement.View", "ESS.SubmitClaim",
                "Bonus.Manage", "Bonus.View",
                "Pf.Enrol", "Pf.Manage", "Pf.View",
                "PfEcr.Export",
                "Esi.Enrol", "Esi.Manage", "Esi.View",
                "EsiReturn.Export",
                "Insurance.Manage", "Insurance.View", "ESS.EnrolInsurance",
                "Tax.Manage", "Tax.View",
                "TaxCompliance.Export",
                "TaxDeclaration.Manage", "TaxDeclaration.View", "ESS.SubmitTaxDeclaration",
                "PriorEmployerIncome.Manage", "PriorEmployerIncome.View", "ESS.SubmitPriorEmployerIncome",
                "User.Manage",
                "Organisation.ManageComplianceProfile",
                "Organisation.ManageAnnouncements",
                "Organisation.ManageDocuments",
                "Organisation.ManageEmail",
                "Lead.Create", "Lead.View", "Lead.Manage",
                "Contact.Create", "Contact.View",
                "Opportunity.Create", "Opportunity.View", "Opportunity.Manage",
                "Automation.View", "Automation.Manage",
                "AiCallAgent.View", "AiCallAgent.Manage",
                "Project.View", "Project.Manage",
                "Billing.View", "Billing.Manage",
            ])
    };

    // What an invited "Employee" user gets, versus the Admin role's full plan grant
    // above — self-service only, no access to HR/Payroll administration or user
    // management. Not itself a Plan (an org doesn't "opt into" this), just the fixed
    // shape of the one non-Admin role signup seeds so Invite has somewhere to assign
    // a restricted teammate to on day one.
    public static readonly string[] EmployeeRolePermissionCodes =
    [
        "ESS.View", "ESS.CheckIn", "ESS.RequestLeave", "ESS.RequestLoan", "ESS.SubmitClaim", "ESS.SubmitTaxDeclaration",
        "ESS.SubmitPriorEmployerIncome", "ESS.EnrolInsurance", "ESS.SignDocument", "ESS.RespondToSurvey", "ESS.RaiseCase",
        "ESS.UpdateOwnProfile", "Goal.ManageOwn", "Review.Acknowledge",
        "Pos.View"
    ];

    // A real middle tier between Admin (everything) and Employee (self only): can
    // see and approve/reject leave for direct reports (Employee.ManagerId), without
    // the org-wide Leave.Approve/Employee.* administration permissions Admin has.
    // Seeded alongside Admin/Employee at signup so Invite always has somewhere real
    // to assign a manager to, the same reasoning as EmployeeRolePermissionCodes.
    public static readonly string[] ManagerRolePermissionCodes =
    [
        "ESS.View", "ESS.CheckIn", "ESS.RequestLeave", "ESS.RaiseCase", "ESS.UpdateOwnProfile", "Team.View", "Leave.ApproveTeam",
        "Goal.ManageOwn", "Goal.ViewTeam", "Review.ManageTeam", "Review.Acknowledge", "SalaryRevision.RequestTeam"
    ];

    public static PlanDefinition Get(string planCode)
        => Plans.TryGetValue(planCode, out var plan)
            ? plan
            : throw new DomainException($"Unknown plan code '{planCode}'.");
}
