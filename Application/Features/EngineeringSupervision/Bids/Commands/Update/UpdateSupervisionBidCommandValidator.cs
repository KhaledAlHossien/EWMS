using FluentValidation;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Update
{
    public class UpdateSupervisionBidCommandValidator : AbstractValidator<UpdateSupervisionBidCommand>
    {
        public UpdateSupervisionBidCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionBidFormValidator());
    }
}
