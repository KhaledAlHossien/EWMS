using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Create
{
    public class CreateSupervisionVisitCommandValidator : AbstractValidator<CreateSupervisionVisitCommand>
    {
        public CreateSupervisionVisitCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي تخصه الزيارة");
            RuleFor(x => x.Dto).SetValidator(new SupervisionVisitFormValidator());
        }
    }
}
