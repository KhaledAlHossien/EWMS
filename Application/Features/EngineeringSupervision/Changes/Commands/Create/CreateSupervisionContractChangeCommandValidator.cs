using FluentValidation;

namespace Application.Features.EngineeringSupervision.Changes.Commands.Create
{
    public class CreateSupervisionContractChangeCommandValidator : AbstractValidator<CreateSupervisionContractChangeCommand>
    {
        public CreateSupervisionContractChangeCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه أمر التغيير");
            RuleFor(x => x.Dto).SetValidator(new SupervisionChangeFormValidator());
        }
    }
}
