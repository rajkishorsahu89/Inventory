using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public class ReopenJobPostingCommandHandler : IRequestHandler<ReopenJobPostingCommand>
{
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReopenJobPostingCommandHandler(IJobPostingRepository jobPostingRepository, IUnitOfWork unitOfWork)
    {
        _jobPostingRepository = jobPostingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ReopenJobPostingCommand request, CancellationToken cancellationToken)
    {
        var jobPosting = await _jobPostingRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Job posting not found.");

        jobPosting.Reopen();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
