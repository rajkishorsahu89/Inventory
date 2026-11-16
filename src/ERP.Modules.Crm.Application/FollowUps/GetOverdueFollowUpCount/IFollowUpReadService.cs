namespace ERP.Modules.Crm.Application.FollowUps.GetOverdueFollowUpCount;

public interface IFollowUpReadService
{
    Task<int> GetOverdueCount(CancellationToken cancellationToken);
}
