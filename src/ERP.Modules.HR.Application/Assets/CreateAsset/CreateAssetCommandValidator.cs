using ERP.Modules.HR.Domain.Assets;
using FluentValidation;

namespace ERP.Modules.HR.Application.Assets.CreateAsset;

public class CreateAssetCommandValidator : AbstractValidator<CreateAssetCommand>
{
    public CreateAssetCommandValidator()
    {
        RuleFor(x => x.AssetTag).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.SerialNumber).MaximumLength(100);
        RuleFor(x => x.Category).IsEnumName(typeof(AssetCategory), caseSensitive: false);
        RuleFor(x => x.Condition).IsEnumName(typeof(AssetCondition), caseSensitive: false);
    }
}
