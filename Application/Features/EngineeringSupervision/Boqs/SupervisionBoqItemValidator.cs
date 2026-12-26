using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Boqs
{
    /// <summary>بند في جدول الكميات، من الإدخال أو من ملف Excel (تطابق أطوال الأعمدة ودقتها)</summary>
    public class SupervisionBoqItemValidator : AbstractValidator<SupervisionBoqItemFormDto>
    {
        public SupervisionBoqItemValidator()
        {
            RuleFor(x => x.Code).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("كود البند مطلوب")
                .MaximumLength(50).WithMessage("كود البند بحد أقصى 50 حرفاً");
            RuleFor(x => x.Section).MaximumLength(150).WithMessage("الباب بحد أقصى 150 حرفاً");
            RuleFor(x => x.Description).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("وصف البند مطلوب")
                .MaximumLength(2000).WithMessage("وصف البند بحد أقصى 2000 حرف");
            RuleFor(x => x.Unit).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("وحدة البند مطلوبة")
                .MaximumLength(30).WithMessage("وحدة البند بحد أقصى 30 حرفاً");
            RuleFor(x => x.Quantity).InclusiveBetween(0, SupervisionItemRules.MaxQuantity).WithMessage("الكمية رقم غير سالب (حتى 999,999,999)")
                .PrecisionScale(18, SupervisionItemRules.QuantityDecimals, true).WithMessage("الكمية بثلاث منازل عشرية على الأكثر");
            RuleFor(x => x.EstimatedUnitPrice).Must(v => v is null or >= 0 and <= SupervisionItemRules.MaxUnitPrice).WithMessage("السعر رقم غير سالب (حتى 999,999,999,999)")
                .PrecisionScale(18, SupervisionItemRules.PriceDecimals, true).WithMessage("السعر بمنزلتين عشريتين على الأكثر");
        }
    }
}
