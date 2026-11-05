using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public class AcceptInterviewCommandHandler : IRequestHandler<AcceptInterviewCommand>
{
    private readonly IInterviewRepository _interviewRepository;
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AcceptInterviewCommandHandler(IInterviewRepository interviewRepository, IJobApplicationRepository applicationRepository, IUnitOfWork unitOfWork)
    {
        _interviewRepository = interviewRepository;
        _applicationRepository = applicationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(AcceptInterviewCommand request, CancellationToken cancellationToken)
    {
        var interview = await _interviewRepository.GetById(request.InterviewId, cancellationToken)
            ?? throw new DomainException("Interview not found.");

        var application = await _applicationRepository.GetById(interview.JobApplicationId, cancellationToken)
            ?? throw new DomainException("Application not found.");

        if (application.CandidateId != request.CandidateId)
            throw new DomainException("Not authorised.");

        interview.AcceptByCandidate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

public class DeclineInterviewCommandHandler : IRequestHandler<DeclineInterviewCommand>
{
    private readonly IInterviewRepository _interviewRepository;
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeclineInterviewCommandHandler(IInterviewRepository interviewRepository, IJobApplicationRepository applicationRepository, IUnitOfWork unitOfWork)
    {
        _interviewRepository = interviewRepository;
        _applicationRepository = applicationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeclineInterviewCommand request, CancellationToken cancellationToken)
    {
        var interview = await _interviewRepository.GetById(request.InterviewId, cancellationToken)
            ?? throw new DomainException("Interview not found.");

        var application = await _applicationRepository.GetById(interview.JobApplicationId, cancellationToken)
            ?? throw new DomainException("Application not found.");

        if (application.CandidateId != request.CandidateId)
            throw new DomainException("Not authorised.");

        interview.DeclineByCandidate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
