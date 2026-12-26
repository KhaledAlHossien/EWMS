using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts
{
    /// <summary>بند عقد. المربوط بجدول الكميات يأخذ كوده ووصفه ووحدته منه، فلا تُطلب</summary>
    public class SupervisionContractItemValidator : AbstractValidator<SupervisionContractItemFormDto>
    {
        public SupervisionContractItemValidator()
        {
            When(x => x.BoqItemId is not > 0, () =>
            {
                RuleFor(x => x.Code).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("كود البند مطلوب")
                    .MaximumLength(50).WithMessage("كود البند بحد أقصى 50 حرفاً");
                RuleFor(x => x.Description).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("وصف البند مطلوب")
                    .MaximumLength(2000).WithMessage("وصف البند بحد أقصى 2000 حرف");
                RuleFor(x => x.Unit).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("وحدة البند مطلوبة")
                    .MaximumLength(30).WithMessage("وحدة البند بحد أقصى 30 حرفاً");
            });
            RuleFor(x => x.Quantity).InclusiveBetween(0, SupervisionItemRules.MaxQuantity).WithMessage("الكمية رقم غير سالب (حتى 999,999,999)")
                .PrecisionScale(18, SupervisionItemRules.QuantityDecimals, true).WithMessage("الكمية بثلاث منازل عشرية على الأكثر");
            RuleFor(x => x.UnitPrice).InclusiveBetween(0, SupervisionItemRules.MaxUnitPrice).WithMessage("السعر رقم غير سالب (حتى 999,999,999,999)")
                .PrecisionScale(18, SupervisionItemRules.PriceDecimals, true).WithMessage("السعر بمنزلتين عشريتين على الأكثر");
        }
    }
}
