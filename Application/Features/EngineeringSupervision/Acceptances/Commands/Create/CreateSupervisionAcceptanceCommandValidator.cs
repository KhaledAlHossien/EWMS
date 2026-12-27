using FluentValidation;

namespace Application.Features.EngineeringSupervision.Acceptances.Commands.Create
{
    public class CreateSupervisionAcceptanceCommandValidator : AbstractValidator<CreateSupervisionAcceptanceCommand>
    {
        public CreateSupervisionAcceptanceCommandValidator()
        {
            RuleFor(x => x.Dto.Kind).Must(SupervisionAcceptanceRules.IsAcceptance).WithMessage("اختر نوع المحضر: استلام مؤقت أو نهائي");
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه المحضر");
            RuleFor(x => x.Dto).SetValidator(new SupervisionAcceptanceFormValidator());
        }
    }
}
