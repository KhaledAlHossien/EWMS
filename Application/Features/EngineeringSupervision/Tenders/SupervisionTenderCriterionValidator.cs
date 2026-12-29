using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders
{
    public class SupervisionTenderCriterionValidator : AbstractValidator<SupervisionTenderCriterionFormDto>
    {
        public SupervisionTenderCriterionValidator()
        {
            RuleFor(x => x.Phase).Must(v => (SupervisionTenderPhase)v is SupervisionTenderPhase.Documents or SupervisionTenderPhase.Technical).WithMessage("مرحلته: الوثائق أو الفني");
            RuleFor(x => x.Title).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("نصّه مطلوب").MaximumLength(200).WithMessage("نصّه بحد أقصى 200 حرف");
            RuleFor(x => x.MaxScore).Must(v => v is > 0 and <= SupervisionTenderRules.MaxPhaseScore && decimal.Round(v, 2) == v)
                .WithMessage("علامته القصوى رقم أكبر من الصفر بمنزلتين عشريتين على الأكثر");
        }
    }
}
