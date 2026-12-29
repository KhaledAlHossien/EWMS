using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders
{
    public class SupervisionTenderItemValidator : AbstractValidator<SupervisionTenderItemFormDto>
    {
        public SupervisionTenderItemValidator()
        {
            RuleFor(x => x.BoqItemId).GreaterThan(0).WithMessage("اختر البند من جدول الكميات");
            RuleFor(x => x.Quantity).Must(v => v > 0 && SupervisionItemRules.IsQuantity(v)).WithMessage("الكمية المطروحة رقم أكبر من الصفر بثلاث منازل عشرية على الأكثر");
        }
    }
}
