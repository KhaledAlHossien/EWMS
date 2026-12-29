using FluentValidation;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Evaluate
{
    public class EvaluateSupervisionBidCommandValidator : AbstractValidator<EvaluateSupervisionBidCommand>
    {
        public EvaluateSupervisionBidCommandValidator()
        {
            RuleFor(x => x.Dto.ExclusionReason).MaximumLength(500).WithMessage("سبب الاستبعاد بحد أقصى 500 حرف");
            RuleFor(x => x.Dto.Scores).MustBeValidItems(new SupervisionBidScoreValidator(), "المعيار", "العلامات", 100);
            RuleFor(x => x.Dto.Answers).MustBeValidItems(new SupervisionChecklistAnswerValidator(), "البند", "بنود بطاقة التحقق", 200);
        }
    }
}
