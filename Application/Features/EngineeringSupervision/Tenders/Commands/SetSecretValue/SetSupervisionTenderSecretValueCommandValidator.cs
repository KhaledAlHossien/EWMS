using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.SetSecretValue
{
    public class SetSupervisionTenderSecretValueCommandValidator : AbstractValidator<SetSupervisionTenderSecretValueCommand>
    {
        public SetSupervisionTenderSecretValueCommandValidator() =>
            RuleFor(x => x.Dto.Value).Must(v => v is null || (v is > 0 and <= SupervisionItemRules.MaxAmount && decimal.Round(v.Value, SupervisionItemRules.PriceDecimals) == v))
                .WithMessage("السعر السري رقم أكبر من الصفر بمنزلتين عشريتين على الأكثر (أو اتركه فارغاً لمسحه)");
    }
}
