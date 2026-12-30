using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Changes
{
    /// <summary>أثر أمر التغيير وحده: ما تحتاجه المعاينة قبل اكتمال بقية النموذج</summary>
    public class SupervisionChangeEffectValidator : AbstractValidator<SupervisionContractChangeFormDto>
    {
        private const int MaxLines = 500;
        private const int MaxDays = 3650;

        public SupervisionChangeEffectValidator()
        {
            RuleFor(x => x.Lines).MustBeValidItems(new SupervisionChangeLineValidator(), max: MaxLines);
            RuleFor(x => x.ValueChange).InclusiveBetween(-SupervisionItemRules.MaxAmount, SupervisionItemRules.MaxAmount).WithMessage("مبلغ التغيير أكبر من الحد المسموح")
                .PrecisionScale(18, SupervisionItemRules.PriceDecimals, true).WithMessage("مبلغ التغيير بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.ExtensionDays).InclusiveBetween(-MaxDays, MaxDays).WithMessage($"أيام التمديد أو التقصير حتى {MaxDays}");
            RuleFor(x => x.JustifiedDays).InclusiveBetween(0, MaxDays).WithMessage($"الأيام المبررة من 0 إلى {MaxDays}")
                .Must((x, days) => days == 0 || x.ExtensionDays == 0)
                .WithMessage("تمديد المدة والأيام المبررة لا يجتمعان في أمر واحد: كلاهما يُنقص أيام الغرامة فتُحسب الأيام مرتين");
            RuleFor(x => x.ExceptionalDecision).MaximumLength(200).WithMessage("القرار الاستثنائي (رقمه وتاريخه) بحد أقصى 200 حرف")
                .Must((x, decision) => string.IsNullOrWhiteSpace(decision) == string.IsNullOrWhiteSpace(x.ExceptionalReason))
                .WithMessage("القرار الاستثنائي وتعليله يُكتبان معاً");
            RuleFor(x => x.ExceptionalReason).MaximumLength(2000).WithMessage("تعليل القرار الاستثنائي بحد أقصى 2000 حرف");
        }
    }
}
