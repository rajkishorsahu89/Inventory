using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.LaunchReviewCycle;

public record LaunchReviewCycleCommand(DateOnly PeriodStart, DateOnly PeriodEnd) : IRequest<LaunchReviewCycleResult>;

// Honest partial-outcome reporting, same shape as bulk leave approve/reject and
// the gratuity/leave-liability fan-outs — a cycle launch touches every active
// employee, and some legitimately can't get a review created (no manager to
// author it, or one already exists for this exact period from an earlier
// launch), so the caller needs to see all three counts, not just "done".
public record LaunchReviewCycleResult(int Created, int SkippedNoManager, int SkippedAlreadyExists);
