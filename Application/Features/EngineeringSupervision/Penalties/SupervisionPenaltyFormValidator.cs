using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Penalties
{
    public class SupervisionPenaltyFormValidator : AbstractValidator<SupervisionPenaltyFormDto>
    {
        public SupervisionPenaltyFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.DelayTo).Must(IsDelayEnd).WithMessage(DelayEndMessage);
            RuleFor(x => x.StatementsTotal).Must(IsTotal).WithMessage(TotalMessage);
        }

        // مشتركة مع معاينة الحساب
        public const string DelayEndMessage = "آخر يوم في التأخير لا يكون في المستقبل";
        public const string TotalMessage = "مجموع الكشوف النهائية رقم أكبر من الصفر بمنزلتين عشريتين على الأكثر (أو اتركه فارغاً)";

        public static bool IsDelayEnd(DateTime? value) => value == null || value.Value.Date <= DateTime.Today;

        public static bool IsTotal(decimal? value) =>
            value is null || (value is > 0 and <= SupervisionItemRules.MaxAmount && decimal.Round(value.Value, SupervisionItemRules.PriceDecimals) == value);
    }
}
