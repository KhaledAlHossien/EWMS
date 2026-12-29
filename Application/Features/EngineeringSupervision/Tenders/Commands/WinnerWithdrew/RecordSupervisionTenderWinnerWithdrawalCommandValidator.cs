using Application.Features.EngineeringSupervision.Contracts;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.WinnerWithdrew
{
    public class RecordSupervisionTenderWinnerWithdrawalCommandValidator : AbstractValidator<RecordSupervisionTenderWinnerWithdrawalCommand>
    {
        public RecordSupervisionTenderWinnerWithdrawalCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionReasonValidator());
    }
}
