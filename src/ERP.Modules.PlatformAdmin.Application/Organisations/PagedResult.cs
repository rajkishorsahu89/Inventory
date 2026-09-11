namespace ERP.Modules.PlatformAdmin.Application.Organisations;

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
