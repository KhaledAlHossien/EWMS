using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts
{
    public class SupervisionContractFormValidator : AbstractValidator<SupervisionContractFormDto>
    {
        public const string ExchangeRateHint = "سعر الصرف رقم موجب (ليرة لكل دولار)";
        public const string ExchangeRateScaleHint = "سعر الصرف بست منازل عشرية على الأكثر";

        public static bool IsExchangeRate(decimal rate) => rate is > 0 and <= 999_999_999m;

        public SupervisionContractFormValidator()
        {
            RuleFor(x => x.ContractorId).GreaterThan(0).WithMessage("اختر المقاول");
            RuleFor(x => x.Number).MaximumLength(50).WithMessage("رقم العقد بحد أقصى 50 حرفاً");
            RuleFor(x => x.Title).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("موضوع العقد مطلوب")
                .MaximumLength(200).WithMessage("موضوع العقد بحد أقصى 200 حرف");
            RuleFor(x => x.Scope).MaximumLength(2000).WithMessage("نطاق العمل بحد أقصى 2000 حرف");
            RuleFor(x => x.Currency).Must(v => Enum.IsDefined((SupervisionCurrency)v)).WithMessage("اختر عملة العقد: دولار أو ليرة سورية");
            RuleFor(x => x.UsdToSypRate).Must(v => v is null || IsExchangeRate(v.Value)).WithMessage(ExchangeRateHint)
                .PrecisionScale(18, 6, true).WithMessage(ExchangeRateScaleHint);
            RuleFor(x => x.Value).Must(v => v is null or >= 0 and <= SupervisionItemRules.MaxAmount).WithMessage("قيمة العقد رقم غير سالب")
                .PrecisionScale(18, 2, true).WithMessage("قيمة العقد بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.Value).Must((x, v) => v is > 0 || x.Items is { Count: > 0 }).WithMessage("اكتب قيمة العقد أو أضف بنوده");
            RuleFor(x => x.DurationDays).InclusiveBetween(1, 3650).WithMessage("مدة العقد بالأيام بين 1 و3650");
            RuleFor(x => x.Terms!).SetValidator(new SupervisionTermsValidator()).When(x => x.Terms != null);
            RuleFor(x => x.PaymentTerms).MaximumLength(1000).WithMessage("شروط الدفع بحد أقصى 1000 حرف");
            RuleFor(x => x.Items).MustBeValidItems(new SupervisionContractItemValidator());
        }
    }
}
