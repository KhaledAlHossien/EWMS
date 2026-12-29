using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Bids
{
    public class SupervisionBidScoreValidator : AbstractValidator<SupervisionBidScoreFormDto>
    {
        public SupervisionBidScoreValidator()
        {
            RuleFor(x => x.CriterionId).GreaterThan(0).WithMessage("غير محدد");
            RuleFor(x => x.Score).Must(v => v is >= 0 and <= SupervisionTenderRules.MaxPhaseScore && decimal.Round(v, 2) == v)
                .WithMessage("علامته رقم غير سالب بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.Note).MaximumLength(300).WithMessage("ملاحظته بحد أقصى 300 حرف");
        }
    }
}
