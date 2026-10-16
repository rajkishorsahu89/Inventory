using ERP.BuildingBlocks.Identity;
using Microsoft.AspNetCore.Http;

namespace ERP.Infrastructure.Identity;

public class CurrentSupplierContext : ICurrentSupplierContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentSupplierContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid SupplierId
    {
        get
        {
            var claim = _httpContextAccessor.HttpContext?.User.FindFirst("supplier_id")?.Value;
            return Guid.TryParse(claim, out var supplierId)
                ? supplierId
                : throw new InvalidOperationException("No supplier resolved for the current request.");
        }
    }
}
