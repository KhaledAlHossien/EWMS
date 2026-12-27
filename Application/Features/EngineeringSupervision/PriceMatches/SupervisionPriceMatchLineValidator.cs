using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.PriceMatches
{
    public class SupervisionPriceMatchLineValidator : AbstractValidator<SupervisionPriceMatchLineFormDto>
    {
        public SupervisionPriceMatchLineValidator()
        {
            RuleFor(x => x.ContractItemId).GreaterThan(0).WithMessage("حدّد بند العقد");
            RuleFor(x => x.StatementsQuantity).Must(SupervisionItemRules.IsQuantity)
                .WithMessage("كمية الكشوف رقم غير سالب (حتى 999,999,999) بثلاث منازل عشرية على الأكثر");
            RuleFor(x => x.Note).MaximumLength(500).WithMessage("الملاحظة بحد أقصى 500 حرف");
        }
    }
}
