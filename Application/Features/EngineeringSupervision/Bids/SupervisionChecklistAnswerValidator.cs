using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Bids
{
    /// <summary>بند في بطاقة تحقق: متطلبات المقاول، أو ما قبل توقيع العقد</summary>
    public class SupervisionChecklistAnswerValidator : AbstractValidator<SupervisionChecklistAnswerFormDto>
    {
        public SupervisionChecklistAnswerValidator()
        {
            RuleFor(x => x.ItemId).GreaterThan(0).WithMessage("غير محدد");
            RuleFor(x => x.Note).MaximumLength(300).WithMessage("ملاحظته بحد أقصى 300 حرف");
        }
    }
}
