using FluentValidation;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Update
{
    public class UpdateSupervisionDocumentCommandValidator : AbstractValidator<UpdateSupervisionDocumentCommand>
    {
        public UpdateSupervisionDocumentCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionDocumentFormValidator());
    }
}
