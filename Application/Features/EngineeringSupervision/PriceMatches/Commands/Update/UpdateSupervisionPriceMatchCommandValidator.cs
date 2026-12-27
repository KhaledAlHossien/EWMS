using FluentValidation;

namespace Application.Features.EngineeringSupervision.PriceMatches.Commands.Update
{
    public class UpdateSupervisionPriceMatchCommandValidator : AbstractValidator<UpdateSupervisionPriceMatchCommand>
    {
        public UpdateSupervisionPriceMatchCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionPriceMatchFormValidator());
    }
}
