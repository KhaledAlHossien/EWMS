using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.ReturnToPreparation
{
    public class ReturnSupervisionContractCommandValidator : AbstractValidator<ReturnSupervisionContractCommand>
    {
        public ReturnSupervisionContractCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionReasonValidator());
        }
    }
}
