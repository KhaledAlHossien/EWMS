using FluentValidation;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Withdraw
{
    public class WithdrawSupervisionBidCommandValidator : AbstractValidator<WithdrawSupervisionBidCommand>
    {
        public WithdrawSupervisionBidCommandValidator()
        {
            RuleFor(x => x.Dto.Reason).Must((x, v) => !x.Dto.Withdraw || !string.IsNullOrWhiteSpace(v)).WithMessage("سبب الانسحاب مطلوب")
                .MaximumLength(500).WithMessage("السبب بحد أقصى 500 حرف");
        }
    }
}
