using Application.Features.EngineeringSupervision.Bids;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.SaveChecklist
{
    public class SaveSupervisionContractChecklistCommandValidator : AbstractValidator<SaveSupervisionContractChecklistCommand>
    {
        public SaveSupervisionContractChecklistCommandValidator()
        {
            RuleFor(x => x.Dto.Answers).NotNull().WithMessage("إجابات البطاقة مطلوبة");
            RuleFor(x => x.Dto.Answers!).MustBeValidItems(new SupervisionChecklistAnswerValidator(), "البند", "بنود بطاقة التحقق", 200);
        }
    }
}
