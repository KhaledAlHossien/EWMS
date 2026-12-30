using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Changes
{
    /// <summary>بند في أمر التغيير: بند العقد يُكتب ما زاد فيه أو نقص، والجديد بكميته وسعره المعلَّل (ونصه إن لم يكن من جدول الكميات)</summary>
    public class SupervisionChangeLineValidator : AbstractValidator<SupervisionContractChangeLineFormDto>
    {
        public SupervisionChangeLineValidator()
        {
            RuleFor(x => x.QuantityChange).Must(v => v != 0).WithMessage("اكتب كمية الزيادة أو النقص (−)")
                .InclusiveBetween(-SupervisionItemRules.MaxQuantity, SupervisionItemRules.MaxQuantity).WithMessage("الكمية حتى 999,999,999")
                .PrecisionScale(18, SupervisionItemRules.QuantityDecimals, true).WithMessage("الكمية بثلاث منازل عشرية على الأكثر");
            When(x => x.ContractItemId is not > 0, () =>
            {
                RuleFor(x => x.QuantityChange).GreaterThanOrEqualTo(0).WithMessage("كمية البند الجديد أكبر من الصفر");
                RuleFor(x => x.UnitPrice).NotNull().WithMessage("سعر البند الجديد مطلوب")
                    .GreaterThan(0).WithMessage("سعر البند الجديد أكبر من الصفر")
                    .LessThanOrEqualTo(SupervisionItemRules.MaxUnitPrice).WithMessage("السعر حتى 999,999,999,999")
                    .PrecisionScale(18, SupervisionItemRules.PriceDecimals, true).WithMessage("السعر بمنزلتين عشريتين على الأكثر");
                RuleFor(x => x.PriceReason).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("علّل سعر البند الجديد (عروض أسعار، تحليل سعر…)")
                    .MaximumLength(1000).WithMessage("تعليل السعر بحد أقصى 1000 حرف");
            });
            When(x => x.ContractItemId is not > 0 && x.BoqItemId is not > 0, () =>
            {
                RuleFor(x => x.Code).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("كود البند مطلوب")
                    .MaximumLength(50).WithMessage("كود البند بحد أقصى 50 حرفاً");
                RuleFor(x => x.Description).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("وصف البند مطلوب")
                    .MaximumLength(2000).WithMessage("وصف البند بحد أقصى 2000 حرف");
                RuleFor(x => x.Unit).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("وحدة البند مطلوبة")
                    .MaximumLength(30).WithMessage("وحدة البند بحد أقصى 30 حرفاً");
            });
        }
    }
}
