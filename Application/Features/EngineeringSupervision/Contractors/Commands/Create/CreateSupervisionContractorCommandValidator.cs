using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.Create
{
    public class CreateSupervisionContractorCommandValidator : AbstractValidator<CreateSupervisionContractorCommand>
    {
        public CreateSupervisionContractorCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionContractorFormValidator());
        }
    }
}
