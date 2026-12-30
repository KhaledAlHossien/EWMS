using FluentValidation;

namespace Application.Features.EngineeringSupervision.Warnings.Commands.Update
{
    public class UpdateSupervisionWarningCommandValidator : AbstractValidator<UpdateSupervisionWarningCommand>
    {
        public UpdateSupervisionWarningCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionWarningFormValidator());
    }
}
