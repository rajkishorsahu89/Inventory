using FluentValidation;

namespace ERP.Modules.Crm.Application.Conversations.SendMessage;

public class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.AgentName).NotEmpty().MaximumLength(200);
    }
}
