using FluentValidation;

namespace Application.Features.EngineeringSupervision.Acceptances.Commands.Update
{
    public class UpdateSupervisionAcceptanceCommandValidator : AbstractValidator<UpdateSupervisionAcceptanceCommand>
    {
        public UpdateSupervisionAcceptanceCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionAcceptanceFormValidator());
    }
}
