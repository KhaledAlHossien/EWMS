using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Create
{
    public class CreateSupervisionContractAnnexCommandValidator : AbstractValidator<CreateSupervisionContractAnnexCommand>
    {
        public CreateSupervisionContractAnnexCommandValidator()
        {
            RuleFor(x => x.Dto.ChangeId).GreaterThan(0).WithMessage("اختر أمر التغيير الذي يصدر عنه الملحق");
            RuleFor(x => x.Dto).SetValidator(new SupervisionDocumentHeaderValidator());
        }
    }
}
