using Application.Features.EngineeringSupervision.Contracts;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Documents.Commands.ReturnToDraft
{
    public class ReturnSupervisionDocumentCommandValidator : AbstractValidator<ReturnSupervisionDocumentCommand>
    {
        public ReturnSupervisionDocumentCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionReasonValidator());
    }
}
