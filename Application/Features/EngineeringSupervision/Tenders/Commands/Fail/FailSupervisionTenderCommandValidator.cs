using Application.Features.EngineeringSupervision.Contracts;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Fail
{
    public class FailSupervisionTenderCommandValidator : AbstractValidator<FailSupervisionTenderCommand>
    {
        public FailSupervisionTenderCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionTenderCloseValidator());
    }
}
