using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.Update
{
    public class UpdateSupervisionContractorCommandValidator : AbstractValidator<UpdateSupervisionContractorCommand>
    {
        public UpdateSupervisionContractorCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionContractorFormValidator());
        }
    }
}
