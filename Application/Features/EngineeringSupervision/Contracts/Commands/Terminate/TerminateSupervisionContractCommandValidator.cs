using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Terminate
{
    public class TerminateSupervisionContractCommandValidator : AbstractValidator<TerminateSupervisionContractCommand>
    {
        public TerminateSupervisionContractCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionReasonValidator());
        }
    }
}
