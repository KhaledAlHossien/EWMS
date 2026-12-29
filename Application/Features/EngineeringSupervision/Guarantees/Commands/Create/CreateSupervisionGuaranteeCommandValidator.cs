using FluentValidation;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Create
{
    public class CreateSupervisionGuaranteeCommandValidator : AbstractValidator<CreateSupervisionGuaranteeCommand>
    {
        public CreateSupervisionGuaranteeCommandValidator()
        {
            RuleFor(x => x.Dto).Must(x => (x.ContractId is > 0) != (x.BidId is > 0)).WithMessage("حدد العقد، أو العرض في عملية التعاقد");
            RuleFor(x => x.Dto).SetValidator(new SupervisionGuaranteeFormValidator());
        }
    }
}
