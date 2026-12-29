using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Bids
{
    public class SupervisionBidFormValidator : AbstractValidator<SupervisionBidFormDto>
    {
        public SupervisionBidFormValidator()
        {
            RuleFor(x => x.ContractorId).GreaterThan(0).WithMessage("اختر المقاول صاحب العرض");
            RuleFor(x => x.DeliveredBy).MaximumLength(150).WithMessage("اسم من سلّم العرض بحد أقصى 150 حرفاً");
            RuleFor(x => x.Notes).MaximumLength(500).WithMessage("الملاحظات بحد أقصى 500 حرف");
        }
    }
}
