using FluentValidation;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Create
{
    public class CreateSupervisionInvestmentHandoverCommandValidator : AbstractValidator<CreateSupervisionInvestmentHandoverCommand>
    {
        public CreateSupervisionInvestmentHandoverCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه المحضر");
            RuleFor(x => x.Dto).SetValidator(new SupervisionInvestmentHandoverFormValidator());
        }
    }
}
