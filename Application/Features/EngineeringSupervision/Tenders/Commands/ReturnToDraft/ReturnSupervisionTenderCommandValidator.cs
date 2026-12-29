using Application.Features.EngineeringSupervision.Contracts;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.ReturnToDraft
{
    public class ReturnSupervisionTenderCommandValidator : AbstractValidator<ReturnSupervisionTenderCommand>
    {
        public ReturnSupervisionTenderCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionReasonValidator());
    }
}
