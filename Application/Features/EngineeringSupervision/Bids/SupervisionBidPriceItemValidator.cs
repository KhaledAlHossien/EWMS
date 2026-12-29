using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Bids
{
    public class SupervisionBidPriceItemValidator : AbstractValidator<SupervisionBidPriceItemFormDto>
    {
        public SupervisionBidPriceItemValidator() =>
            RuleFor(x => x.UnitPrice).Must(v => SupervisionItemRules.IsPrice(v)).WithMessage("السعر الإفرادي رقم غير سالب بمنزلتين عشريتين على الأكثر");
    }
}
