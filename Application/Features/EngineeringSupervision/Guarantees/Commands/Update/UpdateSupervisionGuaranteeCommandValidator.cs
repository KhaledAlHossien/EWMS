using FluentValidation;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Update
{
    public class UpdateSupervisionGuaranteeCommandValidator : AbstractValidator<UpdateSupervisionGuaranteeCommand>
    {
        public UpdateSupervisionGuaranteeCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionGuaranteeFormValidator());
        }
    }
}
