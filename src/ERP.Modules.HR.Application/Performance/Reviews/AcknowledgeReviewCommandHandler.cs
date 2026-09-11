using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Team;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public class AcknowledgeReviewCommandHandler : IRequestHandler<AcknowledgeReviewCommand>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IPerformanceReviewRepository _reviewRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public AcknowledgeReviewCommandHandler(
        IEmployeeReadService employeeReadService,
        IPerformanceReviewRepository reviewRepository,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _employeeReadService = employeeReadService;
        _reviewRepository = reviewRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(AcknowledgeReviewCommand request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);

        var review = await _reviewRepository.GetById(request.ReviewId, cancellationToken)
            ?? throw new DomainException("Review not found.");

        if (review.EmployeeId != me.Id)
            throw new DomainException("You can only acknowledge your own review.");

        review.Acknowledge(request.EmployeeComments);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
