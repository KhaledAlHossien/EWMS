using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Update
{
    public class UpdateSupervisionContractCommandValidator : AbstractValidator<UpdateSupervisionContractCommand>
    {
        public UpdateSupervisionContractCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionContractFormValidator());
        }
    }
}
