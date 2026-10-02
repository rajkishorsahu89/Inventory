namespace ERP.Modules.PlatformAdmin.Application.Organisations;

public record PlatformStatsDto(
    int TotalOrgs,
    int TrialCount,
    int ActiveCount,
    int PastDueCount,
    int ExpiredCount,
    int CancelledCount);
