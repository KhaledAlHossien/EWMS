using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Create
{
    public class CreateSupervisionContractCommandValidator : AbstractValidator<CreateSupervisionContractCommand>
    {
        public CreateSupervisionContractCommandValidator()
        {
            RuleFor(x => x.Dto.ProjectId).GreaterThan(0).WithMessage("حدد مشروع الإشراف");
            RuleFor(x => x.Dto).SetValidator(new SupervisionContractFormValidator());
        }
    }
}
