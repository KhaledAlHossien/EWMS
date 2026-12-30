using FluentValidation;

namespace Application.Features.EngineeringSupervision.Warnings.Commands.Create
{
    public class CreateSupervisionWarningCommandValidator : AbstractValidator<CreateSupervisionWarningCommand>
    {
        public CreateSupervisionWarningCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه الإنذار");
            RuleFor(x => x.Dto).SetValidator(new SupervisionWarningFormValidator());
        }
    }
}
