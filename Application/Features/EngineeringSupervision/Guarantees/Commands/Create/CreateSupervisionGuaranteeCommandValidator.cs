using FluentValidation;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Create
{
    public class CreateSupervisionGuaranteeCommandValidator : AbstractValidator<CreateSupervisionGuaranteeCommand>
    {
        public CreateSupervisionGuaranteeCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("حدد العقد");
            RuleFor(x => x.Dto).SetValidator(new SupervisionGuaranteeFormValidator());
        }
    }
}
