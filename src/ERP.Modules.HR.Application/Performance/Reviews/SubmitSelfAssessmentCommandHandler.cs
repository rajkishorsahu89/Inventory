using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public class SubmitSelfAssessmentCommandHandler : IRequestHandler<SubmitSelfAssessmentCommand>
{
    private readonly IPerformanceReviewRepository _reviewRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitSelfAssessmentCommandHandler(IPerformanceReviewRepository reviewRepository, IUnitOfWork unitOfWork)
    {
        _reviewRepository = reviewRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SubmitSelfAssessmentCommand request, CancellationToken cancellationToken)
    {
        var review = await _reviewRepository.GetById(request.ReviewId, cancellationToken)
            ?? throw new DomainException("Review not found.");

        if (review.EmployeeId != request.EmployeeId)
            throw new DomainException("You can only submit a self-assessment for your own review.");

        review.SubmitSelfAssessment(request.SelfRating, request.SelfComments);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
