using FluentValidation;

namespace Application.Features.EngineeringSupervision.Penalties.Commands.Create
{
    public class CreateSupervisionPenaltyCommandValidator : AbstractValidator<CreateSupervisionPenaltyCommand>
    {
        public CreateSupervisionPenaltyCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي تخصه الغرامة");
            RuleFor(x => x.Dto).SetValidator(new SupervisionPenaltyFormValidator());
        }
    }
}
