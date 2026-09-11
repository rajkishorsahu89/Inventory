using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public record SubmitReviewCommand(Guid ReviewId, int OverallRating, string ManagerComments) : IRequest;
