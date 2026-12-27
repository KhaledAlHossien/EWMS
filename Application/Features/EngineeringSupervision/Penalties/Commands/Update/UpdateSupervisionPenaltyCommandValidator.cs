using FluentValidation;

namespace Application.Features.EngineeringSupervision.Penalties.Commands.Update
{
    public class UpdateSupervisionPenaltyCommandValidator : AbstractValidator<UpdateSupervisionPenaltyCommand>
    {
        public UpdateSupervisionPenaltyCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionPenaltyFormValidator());
    }
}
