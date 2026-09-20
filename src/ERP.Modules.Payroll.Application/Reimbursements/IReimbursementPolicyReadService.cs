namespace ERP.Modules.Payroll.Application.Reimbursements;

public interface IReimbursementPolicyReadService
{
    // Always returns one entry per ReimbursementCategory — a category with no
    // stored row comes back as AutoApproveLimit 0 (never auto-approve), the same
    // "defaults filled in, only overrides stored" shape
    // NotificationService.GetPreferences already uses.
    Task<IReadOnlyList<ReimbursementPolicyDto>> GetAll(Guid tenantId, CancellationToken cancellationToken);
}
