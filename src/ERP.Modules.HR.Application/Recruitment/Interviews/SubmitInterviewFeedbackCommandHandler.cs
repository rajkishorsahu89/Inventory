using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public class SubmitInterviewFeedbackCommandHandler : IRequestHandler<SubmitInterviewFeedbackCommand>
{
    private readonly IInterviewRepository _interviewRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitInterviewFeedbackCommandHandler(IInterviewRepository interviewRepository, IUnitOfWork unitOfWork)
    {
        _interviewRepository = interviewRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SubmitInterviewFeedbackCommand request, CancellationToken cancellationToken)
    {
        var interview = await _interviewRepository.GetById(request.InterviewId, cancellationToken)
            ?? throw new DomainException("Interview not found.");

        interview.SubmitFeedback(request.Rating, request.Feedback, request.TechnicalRating, request.CommunicationRating, request.ProblemSolvingRating, request.CultureFitRating);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
