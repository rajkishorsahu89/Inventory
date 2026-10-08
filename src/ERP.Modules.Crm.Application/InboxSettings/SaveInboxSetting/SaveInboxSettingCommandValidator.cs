using FluentValidation;

namespace ERP.Modules.Crm.Application.InboxSettings.SaveInboxSetting;

public class SaveInboxSettingCommandValidator : AbstractValidator<SaveInboxSettingCommand>
{
    public SaveInboxSettingCommandValidator()
    {
        RuleFor(x => x.Channel).NotEmpty();

        When(x => x.Channel == "WhatsApp" && x.IsEnabled, () =>
        {
            RuleFor(x => x.PhoneNumberId).NotEmpty().WithMessage("Phone Number ID is required for WhatsApp.");
            RuleFor(x => x.AccessToken).NotEmpty().WithMessage("Access Token is required for WhatsApp.");
            RuleFor(x => x.WebhookVerifyToken).NotEmpty().WithMessage("Webhook Verify Token is required for WhatsApp.");
        });

        When(x => x.Channel == "Instagram" && x.IsEnabled, () =>
        {
            RuleFor(x => x.PageId).NotEmpty().WithMessage("Page ID is required for Instagram.");
            RuleFor(x => x.AccessToken).NotEmpty().WithMessage("Access Token is required for Instagram.");
            RuleFor(x => x.WebhookVerifyToken).NotEmpty().WithMessage("Webhook Verify Token is required for Instagram.");
        });

        When(x => x.Channel == "Email" && x.IsEnabled, () =>
        {
            RuleFor(x => x.SmtpHost).NotEmpty().WithMessage("SMTP host is required.");
            RuleFor(x => x.SmtpPort).InclusiveBetween(1, 65535).WithMessage("SMTP port must be 1–65535.");
            RuleFor(x => x.SmtpUser).NotEmpty().WithMessage("SMTP username is required.");
            RuleFor(x => x.FromAddress).NotEmpty().EmailAddress().WithMessage("From address must be a valid email.");
        });
    }
}
