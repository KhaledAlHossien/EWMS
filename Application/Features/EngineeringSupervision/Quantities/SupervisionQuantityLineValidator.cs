using System.Linq.Expressions;
using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Quantities
{
    public class SupervisionQuantityLineValidator : AbstractValidator<SupervisionQuantityLineFormDto>
    {
        public SupervisionQuantityLineValidator()
        {
            RuleFor(x => x.ContractItemId).GreaterThan(0).WithMessage("حدّد بند العقد");
            RuleFor(x => x).Must(x => x.ExecutionQuantity != null || x.SupervisionQuantity != null || x.SurveyQuantity != null || x.ContractorQuantity != null)
                .WithMessage("اكتب كمية واحدة على الأقل (0 إن لم يُنفَّذ منه شيء)");
            Quantity(x => x.ExecutionQuantity, "كمية فريق التنفيذ");
            Quantity(x => x.SupervisionQuantity, "كمية فريق الإشراف");
            Quantity(x => x.SurveyQuantity, "كمية فريق المساحة");
            Quantity(x => x.ContractorQuantity, "كمية المقاول");
            RuleFor(x => x.Note).MaximumLength(500).WithMessage("الملاحظة بحد أقصى 500 حرف");
        }

        private void Quantity(Expression<Func<SupervisionQuantityLineFormDto, decimal?>> field, string label) =>
            RuleFor(field).Must(SupervisionItemRules.IsQuantity).WithMessage($"{label} رقم غير سالب (حتى 999,999,999) بثلاث منازل عشرية على الأكثر");
    }
}
