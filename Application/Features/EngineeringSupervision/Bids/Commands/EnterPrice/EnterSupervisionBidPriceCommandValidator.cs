using FluentValidation;

namespace Application.Features.EngineeringSupervision.Bids.Commands.EnterPrice
{
    public class EnterSupervisionBidPriceCommandValidator : AbstractValidator<EnterSupervisionBidPriceCommand>
    {
        public EnterSupervisionBidPriceCommandValidator()
        {
            RuleFor(x => x.Dto.Price).Must(v => v is null || (v is > 0 and <= SupervisionItemRules.MaxAmount && decimal.Round(v.Value, SupervisionItemRules.PriceDecimals) == v))
                .WithMessage("سعر العرض رقم أكبر من الصفر بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.Dto.DurationDays).Must(v => v is null or >= 1 and <= 3650).WithMessage("مدة التنفيذ بالأيام بين 1 و3650");
            RuleFor(x => x.Dto.OfferNotes).MaximumLength(1000).WithMessage("ملاحظات العرض بحد أقصى 1000 حرف");
            RuleFor(x => x.Dto.Items).MustBeValidItems(new SupervisionBidPriceItemValidator());
        }
    }
}
