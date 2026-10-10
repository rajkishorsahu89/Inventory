using FluentValidation;

namespace ERP.Modules.Crm.Application.Conversations.SendMessage;

public class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.Body)
            .MaximumLength(4000)
            .Must((cmd, body) => !string.IsNullOrWhiteSpace(body) || !string.IsNullOrWhiteSpace(cmd.AttachmentUrl) || cmd.TemplateId.HasValue)
            .WithMessage("Message must have a body, attachment, or template.");

        RuleFor(x => x.AgentName).NotEmpty().MaximumLength(200);
    }
}
