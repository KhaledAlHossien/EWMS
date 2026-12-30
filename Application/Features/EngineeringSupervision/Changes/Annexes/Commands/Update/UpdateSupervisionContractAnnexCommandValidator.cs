using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Update
{
    public class UpdateSupervisionContractAnnexCommandValidator : AbstractValidator<UpdateSupervisionContractAnnexCommand>
    {
        public UpdateSupervisionContractAnnexCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionDocumentHeaderValidator());
    }
}
