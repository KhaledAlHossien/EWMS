using FluentValidation;

namespace Application.Features.EngineeringSupervision.Changes.Commands.Update
{
    public class UpdateSupervisionContractChangeCommandValidator : AbstractValidator<UpdateSupervisionContractChangeCommand>
    {
        public UpdateSupervisionContractChangeCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionChangeFormValidator());
    }
}
