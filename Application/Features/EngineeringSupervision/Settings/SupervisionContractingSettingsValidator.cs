using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Settings
{
    public class SupervisionContractingSettingsValidator : AbstractValidator<SupervisionContractingSettingsDto>
    {
        public SupervisionContractingSettingsValidator()
        {
            RuleFor(x => x.MinAnnouncementDays).InclusiveBetween(0, 365).WithMessage("أقل مدة إعلان بين 0 و365 يوماً");
            RuleFor(x => x.OfferValidityDays).InclusiveBetween(0, 365).WithMessage("مدة التزام العارض بعرضه بين 0 و365 يوماً");
            RuleFor(x => x.DocsPassScore).InclusiveBetween(0, 500).PrecisionScale(5, 2, true).WithMessage("علامة نجاح الوثائق بين 0 و500 بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.TechnicalPassScore).InclusiveBetween(0, 500).PrecisionScale(5, 2, true).WithMessage("علامة النجاح الفني بين 0 و500 بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.TechnicalWeightPercent).InclusiveBetween(0, 100).PrecisionScale(5, 2, true).WithMessage("وزن العلامة الفنية بين 0 و100 بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.ObjectionDays).InclusiveBetween(0, 90).WithMessage("مهلة الاعتراض بين 0 و90 يوماً (0 = بلا مهلة)");
            RuleFor(x => x.CommitteeValidityMonths).InclusiveBetween(1, 60).WithMessage("مدة عمل لجنة الفض بين شهر و60 شهراً");
            RuleFor(x => x.StepTargetDays).InclusiveBetween(1, 90).WithMessage("مهلة إنجاز الخطوة بين يوم و90 يوماً");
        }
    }
}
