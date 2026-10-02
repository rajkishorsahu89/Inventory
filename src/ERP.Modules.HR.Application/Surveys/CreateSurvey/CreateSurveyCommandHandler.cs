using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Branches;
using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Surveys;
using MediatR;

namespace ERP.Modules.HR.Application.Surveys.CreateSurvey;

public class CreateSurveyCommandHandler : IRequestHandler<CreateSurveyCommand, Guid>
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly ISurveyQuestionRepository _questionRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateSurveyCommandHandler(
        ISurveyRepository surveyRepository, ISurveyQuestionRepository questionRepository,
        IDepartmentRepository departmentRepository, IBranchRepository branchRepository,
        ITenantContext tenantContext, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _questionRepository = questionRepository;
        _departmentRepository = departmentRepository;
        _branchRepository = branchRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateSurveyCommand request, CancellationToken cancellationToken)
    {
        if (request.DepartmentId is not null
            && await _departmentRepository.GetById(request.DepartmentId.Value, cancellationToken) is null)
        {
            throw new DomainException("Department not found.");
        }

        if (request.BranchId is not null
            && await _branchRepository.GetById(request.BranchId.Value, cancellationToken) is null)
        {
            throw new DomainException("Branch not found.");
        }

        var survey = Survey.Create(
            _tenantContext.TenantId, request.Title, request.Description, _currentUserContext.UserId,
            request.Question, request.DepartmentId, request.BranchId, request.ScheduledCloseDate);

        await _surveyRepository.Add(survey, cancellationToken);

        var questions = request.Questions ?? [];
        for (var i = 0; i < questions.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(questions[i])) continue;
            var q = SurveyQuestion.Create(_tenantContext.TenantId, survey.Id, questions[i], i + 1);
            await _questionRepository.Add(q, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return survey.Id;
    }
}
