using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.TenderAwards
{
    public class SupervisionTenderAwardFormValidator : AbstractValidator<SupervisionTenderAwardFormDto>
    {
        public SupervisionTenderAwardFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.Value).Must(v => v is null || (v is > 0 and <= SupervisionItemRules.MaxAmount && decimal.Round(v.Value, SupervisionItemRules.PriceDecimals) == v))
                .WithMessage("قيمة الترسية رقم أكبر من الصفر بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.DurationDays).Must(v => v is null or >= 1 and <= 3650).WithMessage("مدة التنفيذ بالأيام بين 1 و3650");
        }
    }
}
