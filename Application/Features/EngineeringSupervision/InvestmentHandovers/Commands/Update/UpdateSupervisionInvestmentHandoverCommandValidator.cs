using FluentValidation;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Update
{
    public class UpdateSupervisionInvestmentHandoverCommandValidator : AbstractValidator<UpdateSupervisionInvestmentHandoverCommand>
    {
        public UpdateSupervisionInvestmentHandoverCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionInvestmentHandoverFormValidator());
    }
}
