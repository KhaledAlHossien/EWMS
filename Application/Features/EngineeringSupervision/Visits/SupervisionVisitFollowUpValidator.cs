using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits
{
    public class SupervisionVisitFollowUpValidator : AbstractValidator<SupervisionVisitFollowUpFormDto>
    {
        public SupervisionVisitFollowUpValidator()
        {
            RuleFor(x => x.FindingId).GreaterThan(0).WithMessage("حدّد الملاحظة");
            RuleFor(x => x.Result).Must(v => Enum.IsDefined((SupervisionFollowUpResult)v)).WithMessage("حدّد نتيجتها: مغلقة أو متابعة مطلوبة");
            RuleFor(x => x.Treatment).MaximumLength(1000).WithMessage("المعالجة بحد أقصى 1000 حرف");
            RuleFor(x => x.Evidence).MaximumLength(500).WithMessage("دليل الإغلاق بحد أقصى 500 حرف")
                .Must((x, v) => x.Result != (int)SupervisionFollowUpResult.Closed || !string.IsNullOrWhiteSpace(v))
                .WithMessage("لا تُغلق الملاحظة إلا بدليل — اكتب ما تحققت منه ومن تحقق");
        }
    }
}
