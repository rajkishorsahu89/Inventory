using System.Reflection;

namespace ERP.Platform.Email;

public record EmailTemplateDefinition(string Code, string Label, string DefaultSubject, string DefaultBody, IReadOnlyList<string> Placeholders);

// The fixed set of system emails a tenant can customize the wording of.
// Subject/Body are real Liquid templates — plain {{ Variable }} interpolation
// works, as do {% if %}/{% for %}/filters. {{ SenderName }} is auto-resolved
// from the tenant's default EmailAccount display name in EmailTemplateService.Render.
//
// HTML bodies live in Email/Templates/*.html (embedded resources) so they can
// be edited as plain HTML without touching C# code.
public static class EmailTemplateCatalog
{
    public const string UserInvited              = "user-invited";
    public const string EmployeeInvited          = "employee-invited";
    public const string PasswordAdminReset       = "password-admin-reset";
    public const string PasswordResetRequested   = "password-reset-requested";
    public const string TaxDeclarationReminder   = "tax-declaration-reminder";

    // Business-event emails — fired automatically by the respective service
    public const string SalesOrderConfirmed      = "sales-order-confirmed";
    public const string QuotationSent            = "quotation-sent";
    public const string PurchaseOrderSent        = "purchase-order-sent";
    public const string ContractSent             = "contract-sent";
    public const string ContractSigningLink      = "contract-signing-link";
    public const string DunningNotice            = "dunning-notice";
    public const string TicketAssigned          = "ticket-assigned";
    public const string TicketUpdated           = "ticket-updated";
    public const string NoticePeriodStarted          = "notice-period-started";
    public const string SubscriptionPortalLinks       = "subscription-portal-links";
    public const string CandidateInterviewScheduled   = "candidate-interview-scheduled";
    public const string CandidateStageAdvanced        = "candidate-stage-advanced";
    public const string CandidateOfferExtended        = "candidate-offer-extended";

    // ── Template loading ──────────────────────────────────────────────────
    // Loads an embedded HTML file from Email/Templates/ by its code name.
    // Throws at startup if any file is missing (fail-fast: bad deploy > silent bug).
    private static string LoadResource(string filename)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .SingleOrDefault(n => n.EndsWith(filename, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"Embedded email template '{filename}' not found. " +
                $"Check ERP.Platform.csproj EmbeddedResource glob and rebuild.");

        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    // Injects a content fragment into the shared _layout.html wrapper.
    private static readonly string _layout = LoadResource("_layout.html");
    private static string Wrap(string contentHtml)
        => _layout.Replace("<!-- BODY_CONTENT -->", contentHtml);

    // Loads a named content template and wraps it in the layout.
    private static string LoadAndWrap(string code) => Wrap(LoadResource($"{code}.html"));

    // ── Definitions ───────────────────────────────────────────────────────
    public static readonly IReadOnlyList<EmailTemplateDefinition> Definitions =
    [
        new(UserInvited,
            "User invited",
            "You've been added to StackKit Labs ERP",
            LoadAndWrap(UserInvited),
            ["FirstName", "RoleName", "LoginUrl", "SenderName"]),

        new(EmployeeInvited,
            "Employee invited",
            "Your StackKit Labs ERP account is ready",
            LoadAndWrap(EmployeeInvited),
            ["FirstName", "RoleName", "LoginUrl", "TemporaryPassword", "SenderName"]),

        new(PasswordAdminReset,
            "Password reset by admin",
            "Your StackKit Labs ERP password was reset",
            LoadAndWrap(PasswordAdminReset),
            ["SenderName"]),

        new(PasswordResetRequested,
            "Password reset requested (self-service)",
            "Reset your StackKit Labs ERP password",
            LoadAndWrap(PasswordResetRequested),
            ["ResetLink", "SenderName"]),

        new(TaxDeclarationReminder,
            "Tax declaration window opened",
            "Submit your tax declaration for FY {{ FyLabel }}",
            LoadAndWrap(TaxDeclarationReminder),
            ["FirstName", "FyLabel", "LoginUrl", "SenderName"]),

        new(SalesOrderConfirmed,
            "Sales order confirmed",
            "Your order {{ SoNumber }} is confirmed — {{ CompanyName }}",
            LoadAndWrap(SalesOrderConfirmed),
            ["CustomerName", "SoNumber", "OrderDate", "CompanyName", "SenderName"]),

        new(QuotationSent,
            "Quotation sent to customer",
            "Quotation {{ QuoteNumber }} from {{ CompanyName }}",
            LoadAndWrap(QuotationSent),
            ["CustomerName", "QuoteNumber", "QuoteDate", "ValidUntil", "CompanyName", "SenderName"]),

        new(PurchaseOrderSent,
            "Purchase order sent to vendor",
            "Purchase Order {{ PoNumber }} — {{ CompanyName }}",
            LoadAndWrap(PurchaseOrderSent),
            ["VendorName", "PoNumber", "OrderDate", "CompanyName", "SenderName"]),

        new(ContractSent,
            "Contract sent to recipient",
            "Contract {{ ContractNumber }} from {{ CompanyName }}",
            LoadAndWrap(ContractSent),
            ["ContractNumber", "CompanyName", "SenderName"]),

        new(ContractSigningLink,
            "Contract signature request",
            "Action Required: Please sign contract {{ ContractNumber }} — {{ CompanyName }}",
            LoadAndWrap(ContractSigningLink),
            ["ContractNumber", "ContractTitle", "PartyName", "SigningUrl", "CompanyName", "SenderName"]),

        new(DunningNotice,
            "Dunning notice (payment reminder)",
            "Payment Reminder: {{ InvoiceNumber }} — {{ LevelLabel }} — {{ CompanyName }}",
            LoadAndWrap(DunningNotice),
            ["CustomerName", "InvoiceNumber", "DueDate", "DaysOverdue", "OutstandingAmount", "LevelLabel", "CompanyName", "SenderName"]),

        new(TicketAssigned,
            "Support ticket assigned",
            "Ticket {{ TicketNumber }} assigned to you — {{ CompanyName }}",
            LoadAndWrap(TicketAssigned),
            ["AssigneeName", "AssignedBy", "TicketNumber", "CustomerName", "Subject", "Priority", "TicketUrl", "CompanyName", "SenderName"]),

        new(TicketUpdated,
            "Support ticket updated",
            "Update on ticket {{ TicketNumber }}: {{ UpdateType }} — {{ CompanyName }}",
            LoadAndWrap(TicketUpdated),
            ["RecipientName", "TicketNumber", "CustomerName", "Subject", "Status", "UpdateType", "UpdatedBy", "Comment", "TicketUrl", "CompanyName", "SenderName"]),

        new(NoticePeriodStarted,
            "Notice period recorded",
            "Your notice period has been recorded – LWD {{ LastWorkingDay }}",
            LoadAndWrap(NoticePeriodStarted),
            ["FirstName", "ResignationDate", "NoticePeriodDays", "LastWorkingDay", "SenderName"]),

        new(SubscriptionPortalLinks,
            "Subscription portal access link",
            "Your subscription portal link — {{ CompanyName }}",
            LoadAndWrap(SubscriptionPortalLinks),
            ["CustomerName", "SubscriptionRows", "LinkCount", "CompanyName", "SenderName"]),

        new(CandidateInterviewScheduled,
            "Interview scheduled (candidate notification)",
            "Interview scheduled: {{ RoundLabel }} — {{ CompanyName }}",
            LoadAndWrap(CandidateInterviewScheduled),
            ["FirstName", "RoundLabel", "ScheduledAt", "CompanyName", "SenderName"]),

        new(CandidateStageAdvanced,
            "Application stage advanced (candidate notification)",
            "Application update: {{ NewStage }} — {{ CompanyName }}",
            LoadAndWrap(CandidateStageAdvanced),
            ["FirstName", "JobTitle", "NewStage", "CompanyName", "SenderName"]),

        new(CandidateOfferExtended,
            "Job offer extended (candidate notification)",
            "You have a job offer — {{ CompanyName }}",
            LoadAndWrap(CandidateOfferExtended),
            ["FirstName", "OfferedCtc", "ProposedStartDate", "CompanyName", "SenderName"])
    ];

    public static EmailTemplateDefinition Get(string code)
        => Definitions.SingleOrDefault(d => d.Code == code)
            ?? throw new ArgumentException($"Unknown email template code '{code}'.");

    // Renders a named catalog template with the given placeholders and returns the full HTML body.
    public static string BuildBodyFromTemplate(string code, IReadOnlyDictionary<string, string> placeholders)
    {
        var def = Get(code);
        return LiquidTemplateRenderer.Render(def.DefaultBody, placeholders);
    }

    // Builds a one-off styled magic-link email (candidate / supplier / customer portals).
    // Variables are known at call time so we render here directly.
    public static string BuildMagicLinkEmail(string organisationName, string signInLink, string portalLabel = "account", string? orgLogoUrl = null)
        => LiquidTemplateRenderer.Render(
            LoadAndWrap("magic-link"),
            new Dictionary<string, string>
            {
                ["OrgName"]     = organisationName,
                ["CompanyName"] = organisationName,
                ["OrgLogoUrl"]  = orgLogoUrl ?? "",
                ["SignInLink"]  = signInLink,
                ["PortalLabel"] = portalLabel,
                ["SenderName"]  = organisationName,
            });
}
