using Application.Features.EngineeringSupervision.Contracts;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Cancel
{
    public class CancelSupervisionTenderCommandValidator : AbstractValidator<CancelSupervisionTenderCommand>
    {
        public CancelSupervisionTenderCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionTenderCloseValidator());
    }
}
