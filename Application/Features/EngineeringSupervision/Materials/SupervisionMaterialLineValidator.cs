using System.Linq.Expressions;
using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Materials
{
    public class SupervisionMaterialLineValidator : AbstractValidator<SupervisionMaterialLineFormDto>
    {
        public SupervisionMaterialLineValidator()
        {
            RuleFor(x => x.MaterialCode).MaximumLength(50).WithMessage("كود المادة بحد أقصى 50 حرفاً");
            RuleFor(x => x.Material).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("اسم المادة مطلوب")
                .MaximumLength(300).WithMessage("اسم المادة بحد أقصى 300 حرف");
            RuleFor(x => x.Unit).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("وحدة المادة مطلوبة")
                .MaximumLength(30).WithMessage("وحدة المادة بحد أقصى 30 حرفاً");
            Quantity(x => x.WithdrawnQuantity, "الكمية المسحوبة");
            Quantity(x => x.ExecutedQuantity, "الكمية المنفذة");
            Quantity(x => x.ReturnedQuantity, "الكمية المعادة");
            RuleFor(x => x.UnitPrice).Must(SupervisionItemRules.IsPrice).WithMessage("السعر رقم غير سالب (حتى 999,999,999,999) بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.ProposedAction).MaximumLength(300).WithMessage("الإجراء المقترح بحد أقصى 300 حرف");
        }

        private void Quantity(Expression<Func<SupervisionMaterialLineFormDto, decimal>> field, string label) =>
            RuleFor(field).Must(v => SupervisionItemRules.IsQuantity(v)).WithMessage($"{label} رقم غير سالب (حتى 999,999,999) بثلاث منازل عشرية على الأكثر");
    }
}
