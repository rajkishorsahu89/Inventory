namespace ERP.Platform.Billing;

public record BillingPlanDefinition(
    string PlanCode,
    string DisplayName,
    string Description,
    decimal MonthlyPrice,
    decimal AnnualMonthlyPrice,
    int IncludedSeats,
    decimal ExtraSeatMonthlyPrice,
    string[] ModuleCodes);

public record AddOnDefinition(
    string ModuleCode,
    string DisplayName,
    decimal MonthlyPrice);

public static class BillingPlanCatalog
{
    public static readonly IReadOnlyList<BillingPlanDefinition> Plans =
    [
        new("STARTER", "Starter", "Core HR, Finance & CRM for small teams.",
            MonthlyPrice: 1999m, AnnualMonthlyPrice: 1666m, IncludedSeats: 5, ExtraSeatMonthlyPrice: 199m,
            ModuleCodes: ["HR", "FINANCE", "CRM", "INVENTORY", "PURCHASE", "SALES"]),

        new("PROFESSIONAL", "Professional", "Everything in Starter plus advanced modules.",
            MonthlyPrice: 7999m, AnnualMonthlyPrice: 6665m, IncludedSeats: 25, ExtraSeatMonthlyPrice: 149m,
            ModuleCodes: ["HR", "PAYROLL", "FINANCE", "CRM", "INVENTORY", "PURCHASE", "SALES", "PRODUCTION", "POS", "QUALITY"]),

        new("ENTERPRISE", "Enterprise", "All modules, unlimited seats, priority support.",
            MonthlyPrice: 19999m, AnnualMonthlyPrice: 16665m, IncludedSeats: int.MaxValue, ExtraSeatMonthlyPrice: 0m,
            ModuleCodes: ["HR", "PAYROLL", "BENEFITS", "FINANCE", "CRM", "INVENTORY", "PURCHASE", "SALES",
                          "PRODUCTION", "POS", "QUALITY", "ASSETS", "PROJECTS", "CAREERS",
                          "CUSTOMER_PORTAL", "SUPPLIER_PORTAL",
                          "CONTRACTS", "MAINTENANCE", "SUBSCRIPTIONS", "WORKFLOWS"]),
    ];

    public static readonly IReadOnlyList<AddOnDefinition> AddOns =
    [
        new("PAYROLL",          "Payroll & Statutory",    999m),
        new("PRODUCTION",       "Production Planning",    799m),
        new("POS",              "Point of Sale",          499m),
        new("QUALITY",          "Quality Control",        499m),
        new("ASSETS",           "Asset Management",       399m),
        new("PROJECTS",         "Project Tracking",       599m),
        new("CUSTOMER_PORTAL",  "Customer Portal",        399m),
        new("SUPPLIER_PORTAL",  "Supplier Portal",        399m),
        new("CAREERS",          "Careers Portal",         299m),
        new("BENEFITS",         "Benefits & Insurance",   499m),
        new("CONTRACTS",        "Contracts Management",   499m),
        new("MAINTENANCE",      "Maintenance Module",     399m),
        new("SUBSCRIPTIONS",    "Subscriptions & Billing",599m),
        new("WORKFLOWS",        "Workflow Engine",        499m),
    ];

    public static BillingPlanDefinition? GetPlan(string planCode)
        => Plans.FirstOrDefault(p => p.PlanCode == planCode);

    public static AddOnDefinition? GetAddOn(string moduleCode)
        => AddOns.FirstOrDefault(a => a.ModuleCode == moduleCode);
}
