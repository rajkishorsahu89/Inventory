namespace ERP.Modules.HR.Domain.Onboarding;

// Seeded onto every new Employee at creation (see CreateEmployeeCommandHandler)
// so onboarding starts as a real, trackable checklist instead of nothing at all.
public static class DefaultOnboardingTasks
{
    public static readonly IReadOnlyList<(string Title, OnboardingTaskCategory Category)> Items =
    [
        ("Collect signed offer letter & ID proof", OnboardingTaskCategory.Documentation),
        ("Set up company email & system accounts", OnboardingTaskCategory.AccountSetup),
        ("Assign laptop & equipment", OnboardingTaskCategory.Equipment),
        ("Complete orientation training", OnboardingTaskCategory.Training),
        ("Add to payroll & benefits enrollment", OnboardingTaskCategory.Other)
    ];
}
