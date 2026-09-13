using ERP.BuildingBlocks.Identity;
using Microsoft.AspNetCore.Http;

namespace ERP.Infrastructure.Identity;

public class CurrentCandidateContext : ICurrentCandidateContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentCandidateContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid CandidateId
    {
        get
        {
            var claim = _httpContextAccessor.HttpContext?.User.FindFirst("candidate_id")?.Value;
            return Guid.TryParse(claim, out var candidateId)
                ? candidateId
                : throw new InvalidOperationException("No candidate resolved for the current request.");
        }
    }
}
