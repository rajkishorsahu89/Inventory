namespace ERP.Modules.HR.Domain.Offboarding;

// Seeded onto an Employee the moment Offboard() runs (see
// OffboardEmployeeCommandHandler) so an exit starts as a real, trackable
// checklist instead of just a status flip.
public static class DefaultOffboardingTasks
{
    public static readonly IReadOnlyList<(string Title, OffboardingTaskCategory Category)> Items =
    [
        ("Collect company assets (laptop, ID card, etc.)", OffboardingTaskCategory.AssetReturn),
        ("Revoke system & email access", OffboardingTaskCategory.AccessRevocation),
        ("Process full & final settlement", OffboardingTaskCategory.FinalSettlement),
        ("Collect resignation/relieving letter acknowledgement", OffboardingTaskCategory.Documentation),
        ("Conduct exit interview", OffboardingTaskCategory.Other)
    ];
}
