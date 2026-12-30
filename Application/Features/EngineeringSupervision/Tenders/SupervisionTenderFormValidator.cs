using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>طلب التعاقد: حدوده هنا؛ وما يلزم لاعتماده (المبرر، حجز الاعتماد، المعايير) في SupervisionTenderRules فتُحفظ المسودة ناقصة</summary>
    public class SupervisionTenderFormValidator : AbstractValidator<SupervisionTenderFormDto>
    {
        public const string PathMessage = "اختر مسار التعاقد: مباشر، أو مناقصة وعروض أسعار، أو متعدد المراحل";
        private const int MaxCriteria = 60;

        public SupervisionTenderFormValidator()
        {
            RuleFor(x => x.Title).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("موضوع التعاقد مطلوب")
                .MaximumLength(200).WithMessage("موضوع التعاقد بحد أقصى 200 حرف");
            RuleFor(x => x.Scope).MaximumLength(2000).WithMessage("نطاق الأعمال بحد أقصى 2000 حرف");
            RuleFor(x => x.InquiryContact).MaximumLength(200).WithMessage("جهة الاستفسار بحد أقصى 200 حرف");
            RuleFor(x => x.Path).Must(v => Enum.IsDefined((SupervisionTenderPath)v)).WithMessage(PathMessage);
            RuleFor(x => x.RequestingParty).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("الجهة الطالبة مطلوبة")
                .MaximumLength(200).WithMessage("الجهة الطالبة بحد أقصى 200 حرف");
            RuleFor(x => x.Justification).MaximumLength(2000).WithMessage("المبررات بحد أقصى 2000 حرف");
            RuleFor(x => x.BudgetLine).MaximumLength(100).WithMessage("بند الموازنة بحد أقصى 100 حرف");
            RuleFor(x => x.ReservationNumber).MaximumLength(50).WithMessage("رقم حجز الاعتماد بحد أقصى 50 حرفاً");
            RuleFor(x => x.Currency).Must(v => Enum.IsDefined((SupervisionCurrency)v)).WithMessage("اختر عملة العملية: دولار أو ليرة سورية");
            RuleFor(x => x.ReservedAmount).Must(IsAmount).WithMessage("مبلغ الحجز رقم أكبر من الصفر بمنزلتين عشريتين على الأكثر (أو اتركه فارغاً)");
            RuleFor(x => x.EstimatedValue).Must(IsAmount).WithMessage("الكلفة التقديرية رقم أكبر من الصفر بمنزلتين عشريتين على الأكثر (أو اتركها فارغة)");
            RuleFor(x => x.InitialGuaranteeAmount).Must(v => v == 0 || IsAmount(v)).WithMessage("التأمين الأولي رقم غير سالب بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.MaxDurationDays).InclusiveBetween(1, 3650).WithMessage("أقصى مدة للتنفيذ بالأيام بين 1 و3650");
            RuleFor(x => x.OfferValidityDays).Must(v => v is null or >= 0 and <= 365).WithMessage("مدة التزام العارض بعرضه بين 0 و365 يوماً");
            RuleFor(x => x.Terms!).SetValidator(new SupervisionTermsValidator()).When(x => x.Terms != null);
            RuleFor(x => x.PaymentTerms).MaximumLength(1000).WithMessage("شروط الدفع بحد أقصى 1000 حرف");
            RuleFor(x => x.DocsPassScore).Must(IsScore).WithMessage("حد نجاح الوثائق بين 0 و500 بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.TechnicalPassScore).Must(IsScore).WithMessage("حد النجاح الفني بين 0 و500 بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.TechnicalWeightPercent).Must(v => IsScore(v) && v is not > 100).WithMessage("وزن العلامة الفنية بين 0 و100 بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.Items).MustBeValidItems(new SupervisionTenderItemValidator());
            RuleFor(x => x.Criteria).MustBeValidItems(new SupervisionTenderCriterionValidator(), "المعيار", "المعايير", MaxCriteria);
            RuleFor(x => x.Criteria).Must(v => v == null || v.Where(c => c != null).GroupBy(c => c.Phase).All(g => g.Sum(c => c.MaxScore) <= SupervisionTenderRules.MaxPhaseScore))
                .WithMessage($"مجموع علامات المرحلة الواحدة {SupervisionTenderRules.MaxPhaseScore:0} على الأكثر");
        }

        private static bool IsAmount(decimal? value) =>
            value is null || (value is > 0 and <= SupervisionItemRules.MaxAmount && decimal.Round(value.Value, SupervisionItemRules.PriceDecimals) == value);

        private static bool IsScore(decimal? value) =>
            value is null || (value is >= 0 and <= SupervisionTenderRules.MaxPhaseScore && decimal.Round(value.Value, 2) == value);
    }
}
