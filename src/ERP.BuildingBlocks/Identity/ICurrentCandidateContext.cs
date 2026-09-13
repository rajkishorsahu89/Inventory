namespace ERP.BuildingBlocks.Identity;

// Resolved per-request from a CandidateAuth-scheme JWT's "candidate_id" claim,
// mirroring ICurrentUserContext — kept as a separate interface rather than
// overloading ICurrentUserContext because a candidate is not a platform User (no
// UserId/NameIdentifier claim exists on this token at all).
public interface ICurrentCandidateContext
{
    Guid CandidateId { get; }
}
