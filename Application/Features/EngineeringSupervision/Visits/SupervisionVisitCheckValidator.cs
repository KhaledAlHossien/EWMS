using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits
{
    public class SupervisionVisitCheckValidator : AbstractValidator<SupervisionVisitCheckFormDto>
    {
        /// <param name="quality">تقرير لجنة الجودة: تقييماته أربعة غير نتائج الزيارة</param>
        public SupervisionVisitCheckValidator(bool quality = false)
        {
            RuleFor(x => x.Subject).NotEmpty().WithMessage("اكتب العمل أو المادة وموقعها").MaximumLength(500).WithMessage("العمل أو المادة بحد أقصى 500 حرف");
            RuleFor(x => x.Reference).MaximumLength(300).WithMessage("المستند المرجعي بحد أقصى 300 حرف");
            RuleFor(x => x.Result).Must(v => SupervisionVisitRules.IsCheckResult(v, quality)).WithMessage(quality
                ? "حدّد التقييم: مطابق، أو مطابق مع ملاحظات، أو غير مطابق جزئياً، أو عدم مطابقة جسيمة أو حرجة"
                : "حدّد النتيجة: مطابق أو غير مطابق أو يلزم فحص");
        }
    }
}
