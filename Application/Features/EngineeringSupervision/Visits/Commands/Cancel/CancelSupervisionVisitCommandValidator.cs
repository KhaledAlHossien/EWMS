using Application.Features.EngineeringSupervision.Contracts;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Cancel
{
    public class CancelSupervisionVisitCommandValidator : AbstractValidator<CancelSupervisionVisitCommand>
    {
        public CancelSupervisionVisitCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionReasonValidator());
    }
}
