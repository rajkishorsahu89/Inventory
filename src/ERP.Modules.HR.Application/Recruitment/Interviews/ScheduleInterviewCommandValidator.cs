using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public class ScheduleInterviewCommandValidator : AbstractValidator<ScheduleInterviewCommand>
{
    public ScheduleInterviewCommandValidator()
    {
        RuleFor(x => x.JobApplicationId).NotEmpty();
        RuleFor(x => x.InterviewerEmployeeId).NotEmpty();
        RuleFor(x => x.ScheduledAt).NotEmpty();
    }
}
