using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public class CloseJobPostingCommandHandler : IRequestHandler<CloseJobPostingCommand>
{
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CloseJobPostingCommandHandler(IJobPostingRepository jobPostingRepository, IUnitOfWork unitOfWork)
    {
        _jobPostingRepository = jobPostingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CloseJobPostingCommand request, CancellationToken cancellationToken)
    {
        var jobPosting = await _jobPostingRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Job posting not found.");

        jobPosting.Close();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
