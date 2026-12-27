using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits
{
    public class SupervisionVisitCheckValidator : AbstractValidator<SupervisionVisitCheckFormDto>
    {
        public SupervisionVisitCheckValidator()
        {
            RuleFor(x => x.Subject).NotEmpty().WithMessage("اكتب العمل أو المادة وموقعها").MaximumLength(500).WithMessage("العمل أو المادة بحد أقصى 500 حرف");
            RuleFor(x => x.Reference).MaximumLength(300).WithMessage("المستند المرجعي بحد أقصى 300 حرف");
            RuleFor(x => x.Result).Must(v => Enum.IsDefined((SupervisionCheckResult)v)).WithMessage("حدّد النتيجة: مطابق أو غير مطابق أو يلزم فحص");
        }
    }
}
