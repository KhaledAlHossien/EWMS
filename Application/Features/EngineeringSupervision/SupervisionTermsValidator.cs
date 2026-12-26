using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>الشروط المالية والمدد: قاعدة واحدة لإعدادات الفرع وللعقد (تطابق دقة الأعمدة)</summary>
    public class SupervisionTermsValidator : AbstractValidator<SupervisionTermsDto>
    {
        public SupervisionTermsValidator()
        {
            RuleFor(x => x.DailyPenaltyPercent).InclusiveBetween(0, 100).WithMessage("نسبة الغرامة اليومية بين 0 و100")
                .PrecisionScale(7, 4, true).WithMessage("نسبة الغرامة اليومية بأربع منازل عشرية على الأكثر");
            RuleFor(x => x.PenaltyDoublesEveryDays).InclusiveBetween(1, 3650).When(x => x.PenaltyDoublesEveryDays != null)
                .WithMessage("مدة مضاعفة الغرامة بالأيام: رقم موجب، أو فارغة إن كانت لا تتضاعف");
            Percent(x => x.PenaltyCapPercent, "سقف الغرامة");
            RuleFor(x => x.MaxDelayDays).InclusiveBetween(1, 3650).When(x => x.MaxDelayDays != null)
                .WithMessage("أقصى مدة تأخير بالأيام: رقم موجب، أو فارغة إن كانت بلا حد");
            Percent(x => x.FinalGuaranteePercent, "نسبة التأمين النهائي");
            Percent(x => x.RetentionPercent, "نسبة المحتجز من الكشوف");
            Percent(x => x.ChangeLimitPercent, "حد أوامر التغيير");
            RuleFor(x => x.WarrantyMonths).InclusiveBetween(0, 240).WithMessage("مدة الضمان بالأشهر بين 0 و240");
        }

        private void Percent(System.Linq.Expressions.Expression<Func<SupervisionTermsDto, decimal>> field, string name) =>
            RuleFor(field).InclusiveBetween(0, 100).WithMessage($"{name} بين 0 و100")
                .PrecisionScale(5, 2, true).WithMessage($"{name} بمنزلتين عشريتين على الأكثر");
    }
}
