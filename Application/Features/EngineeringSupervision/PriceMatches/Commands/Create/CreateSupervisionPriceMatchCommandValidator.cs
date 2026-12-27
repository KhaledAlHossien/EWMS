using FluentValidation;

namespace Application.Features.EngineeringSupervision.PriceMatches.Commands.Create
{
    public class CreateSupervisionPriceMatchCommandValidator : AbstractValidator<CreateSupervisionPriceMatchCommand>
    {
        public CreateSupervisionPriceMatchCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي تخصه المطابقة");
            RuleFor(x => x.Dto).SetValidator(new SupervisionPriceMatchFormValidator());
        }
    }
}
