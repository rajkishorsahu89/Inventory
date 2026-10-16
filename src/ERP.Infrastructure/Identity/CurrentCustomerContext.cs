using ERP.BuildingBlocks.Identity;
using Microsoft.AspNetCore.Http;

namespace ERP.Infrastructure.Identity;

public class CurrentCustomerContext : ICurrentCustomerContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentCustomerContext(IHttpContextAccessor httpContextAccessor)
        => _httpContextAccessor = httpContextAccessor;

    public Guid CustomerId
    {
        get
        {
            var claim = _httpContextAccessor.HttpContext?.User.FindFirst("customer_id")?.Value;
            return Guid.TryParse(claim, out var customerId)
                ? customerId
                : throw new InvalidOperationException("No customer resolved for the current request.");
        }
    }
}
