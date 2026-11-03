namespace ERP.Platform.Email;

public record EmailTemplateDefinition(string Code, string Label, string DefaultSubject, string DefaultBody, IReadOnlyList<string> Placeholders);

// The fixed set of system emails a tenant can customize the wording of —
// deliberately a small, curated subset (the identity/access emails a tenant's
// own users see) rather than every one of the dozen-plus call sites across the
// codebase that send email; recruitment/candidate-facing emails and system
// alerts still use their own hardcoded content, not this catalog.
// Subject/Body are real Liquid templates (see LiquidTemplateRenderer) — plain
// {{ Variable }} interpolation still works exactly like the old string-replace
// did, but {% if %}/{% for %}/filters are now available too; the User invited
// default below uses a conditional to show the point. {{ SenderName }}
// resolves to the tenant's default EmailAccount's display name (see
// EmailTemplateService.Render) — falls back to "AdvancedERP" if the tenant
// hasn't set one up.
public static class EmailTemplateCatalog
{
    public const string UserInvited = "user-invited";
    public const string EmployeeInvited = "employee-invited";
    public const string PasswordAdminReset = "password-admin-reset";
    public const string PasswordResetRequested = "password-reset-requested";
    public const string TaxDeclarationReminder = "tax-declaration-reminder";

    public static readonly IReadOnlyList<EmailTemplateDefinition> Definitions =
    [
        new EmailTemplateDefinition(
            UserInvited,
            "User invited",
            "You've been added to AdvancedERP",
            "<p>Hi {{ FirstName }},</p><p>You've been added to your organisation's AdvancedERP workspace as {{ RoleName }}. " +
            "Sign in at <a href=\"{{ LoginUrl }}\">{{ LoginUrl }}</a> with this email address and the password your admin gave you.</p>" +
            "{% if RoleName == \"Admin\" %}<p>As an admin, you'll have full access to every module and can invite more teammates.</p>{% endif %}" +
            "<p>— {{ SenderName }}</p>",
            ["FirstName", "RoleName", "LoginUrl", "SenderName"]),

        new EmailTemplateDefinition(
            EmployeeInvited,
            "Employee invited",
            "Welcome to AdvancedERP",
            "<p>Hi {{ FirstName }},</p><p>An account was created for you in your organisation's AdvancedERP workspace as {{ RoleName }}. " +
            "Sign in at <a href=\"{{ LoginUrl }}\">{{ LoginUrl }}</a> with this email address and the temporary password below:</p>" +
            "<p><strong>{{ TemporaryPassword }}</strong></p>" +
            "<p>You'll be asked to change it as soon as you sign in.</p>" +
            "<p>— {{ SenderName }}</p>",
            ["FirstName", "RoleName", "LoginUrl", "TemporaryPassword", "SenderName"]),

        new EmailTemplateDefinition(
            PasswordAdminReset,
            "Password reset by admin",
            "Your AdvancedERP password was reset",
            "<p>An administrator in your organisation just reset your password. " +
            "If you didn't expect this, contact them directly.</p><p>— {{ SenderName }}</p>",
            ["SenderName"]),

        new EmailTemplateDefinition(
            PasswordResetRequested,
            "Password reset requested (self-service)",
            "Reset your AdvancedERP password",
            "<p>Click the link below to choose a new password. This link expires in 1 hour and can only be used once.</p>" +
            "<p><a href=\"{{ ResetLink }}\">Reset your password</a></p>" +
            "<p>If you didn't request this, you can ignore this email.</p><p>— {{ SenderName }}</p>",
            ["ResetLink", "SenderName"]),

        new EmailTemplateDefinition(
            TaxDeclarationReminder,
            "Tax declaration window opened",
            "Submit your tax declaration for FY {{ FyLabel }}",
            "<p>Hi {{ FirstName }},</p>" +
            "<p>Your organisation has opened the tax declaration window for FY {{ FyLabel }}. " +
            "Please log in to the Employee Self Service portal and submit your investment declarations " +
            "so that your TDS can be calculated accurately for the year.</p>" +
            "<p>Log in at <a href=\"{{ LoginUrl }}\">{{ LoginUrl }}</a> and go to <strong>My Tax Declaration</strong>.</p>" +
            "<p>— {{ SenderName }}</p>",
            ["FirstName", "FyLabel", "LoginUrl", "SenderName"])
    ];

    public static EmailTemplateDefinition Get(string code)
        => Definitions.SingleOrDefault(d => d.Code == code)
            ?? throw new ArgumentException($"Unknown email template code '{code}'.");
}
