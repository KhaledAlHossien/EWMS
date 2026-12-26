using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Cancel
{
    public class CancelSupervisionContractCommandValidator : AbstractValidator<CancelSupervisionContractCommand>
    {
        public CancelSupervisionContractCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionReasonValidator());
        }
    }
}
